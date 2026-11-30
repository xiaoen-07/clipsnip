import {createInterface} from 'node:readline';
import {readFile} from 'node:fs/promises';
import {createConnection} from 'node:net';
import {spawn} from 'node:child_process';
import {join, dirname} from 'node:path';
import {fileURLToPath, pathToFileURL} from 'node:url';

const home=process.env.CLIPSNIP_HOME || join(dirname(fileURLToPath(import.meta.url)), 'native');
const resource='ui://clipsnip/sidebar.html';
const icon={src:'data:image/svg+xml,'+encodeURIComponent('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><rect x="5" y="5" width="14" height="14" rx="3" fill="#3675e8"/><path d="M8 2v6H2m14-6v6h6M2 16h6v6m8 0v-6h6" fill="none" stroke="#80baff" stroke-width="2"/></svg>'),mimeType:'image/svg+xml',sizes:['any']};
const tools=[
  {name:'open_screenshot',title:'截图助手',description:'打开本机截图助手侧栏界面。仅切换入口，不截屏。',inputSchema:{type:'object',properties:{},additionalProperties:false},annotations:{readOnlyHint:false,destructiveHint:false,openWorldHint:false},icons:[icon],_meta:{ui:{resourceUri:resource,visibility:['app','model']},'openai/ui':{entrypoints:[{type:'global'},{type:'thread'}]}}},
  {name:'capture_region',title:'框选截图',description:'由用户拖动框选屏幕，选中后将图片复制到本机剪贴板。Esc 取消。不会将截图返回模型或写入文件。',inputSchema:{type:'object',properties:{},additionalProperties:false},annotations:{readOnlyHint:false,destructiveHint:false,openWorldHint:false},_meta:{ui:{visibility:['app']}}},
  {name:'configure_hotkey',title:'修改截图快捷键',description:'打开本机快捷键设置窗口，由用户设置新的截图快捷键。',inputSchema:{type:'object',properties:{},additionalProperties:false},annotations:{readOnlyHint:false,destructiveHint:false,openWorldHint:false},_meta:{ui:{visibility:['app']}}},
  {name:'screenshot_status',title:'截图状态',description:'读取本机截图助手的快捷键和运行状态，不读取图片。',inputSchema:{type:'object',properties:{},additionalProperties:false},annotations:{readOnlyHint:true,destructiveHint:false,openWorldHint:false},_meta:{ui:{visibility:['app']}}}
];
export function control(command,timeout=175000) {
  return new Promise((resolve,reject)=> {
    const socket=createConnection('\\\\.\\pipe\\ClipSnip_Control_v1'); let data='';
    socket.setEncoding('utf8'); socket.setTimeout(timeout,()=>socket.destroy(new Error('等待截图工具超时，请按 Esc 取消后重试。')));
    socket.on('connect',()=>socket.write(command+'\n'));
    socket.on('data',chunk=> { data+=chunk; if(data.length>65536) {socket.destroy(new Error('Invalid local response')); return;} if(data.includes('\n')) { try {const result=JSON.parse(data.slice(0,data.indexOf('\n'))); socket.end(); result.error?reject(new Error(result.error)):resolve(result);} catch(e){socket.destroy();reject(e);} } });
    socket.on('error',reject);
    socket.on('end',()=> {if(!data.includes('\n')) reject(new Error('截图工具连接已关闭'));});
  });
}
async function ensureRunning() {
  try {await control('status',1500);return;} catch {}
  const child=spawn(join(home,'ClipSnip.exe'),['--sidebar'],{detached:true,stdio:'ignore',windowsHide:false});
  let launchError; child.on('error',e=>{launchError=e;}); child.unref();
  for(let i=0;i<35;i++) {if(launchError) throw launchError; await new Promise(r=>setTimeout(r,150));try {await control('status',1500);return;} catch {}}
  throw new Error('本机截图助手未能启动，请先运行安装脚本，并检查 CLIPSNIP_HOME 下的 ClipSnip.exe。');
}
export async function dispatch(method,params={}) {
  if(method==='initialize') return {protocolVersion:'2025-11-25',capabilities:{tools:{},resources:{}},serverInfo:{name:'clipsnip',title:'截图助手',version:'1.0.0',icons:[icon]}};
  if(method==='ping') return {};
  if(method==='tools/list') return {tools};
  if(method==='resources/list') return {resources:[{uri:resource,name:'截图助手',mimeType:'text/html;profile=mcp-app'}]};
  if(method==='resources/templates/list') return {resourceTemplates:[]};
  if(method==='resources/read') {
    if(params.uri!==resource) throw new Error('Unknown UI resource');
    return {contents:[{uri:resource,mimeType:'text/html;profile=mcp-app',text:await readFile(new URL('./sidebar.html',import.meta.url),'utf8'),_meta:{ui:{csp:{connectDomains:[],resourceDomains:[]}},'openai/ui':{preferredDisplayMode:'fullscreen',availableDisplayModes:['fullscreen','inline']}}}]};
  }
  if(method==='tools/call') {
    const commands={open_screenshot:'sidebar',capture_region:'capture',configure_hotkey:'settings',screenshot_status:'status'};
    if(!Object.hasOwn(commands,params.name)) throw new Error('Unknown tool');
    if(params.arguments && Object.keys(params.arguments).length) throw new Error('This tool takes no arguments');
    await ensureRunning();
    const status=await control(commands[params.name]);
    return {content:[{type:'text',text:JSON.stringify(status)}],structuredContent:status};
  }
  throw Object.assign(new Error('Method not found'),{code:-32601});
}
export function serve(input=process.stdin,output=process.stdout) {
const lines=createInterface({input,crlfDelay:Infinity});
lines.on('line',async line=> {
  let request;
  try {request=JSON.parse(line);} catch {output.write(JSON.stringify({jsonrpc:'2.0',id:null,error:{code:-32700,message:'Parse error'}})+'\n');return;}
  if(!request || Array.isArray(request) || request.jsonrpc!=='2.0' || typeof request.method!=='string') {output.write(JSON.stringify({jsonrpc:'2.0',id:null,error:{code:-32600,message:'Invalid Request'}})+'\n');return;}
  if(!Object.hasOwn(request,'id')) return;
  try {const result=await dispatch(request.method,request.params);output.write(JSON.stringify({jsonrpc:'2.0',id:request.id,result})+'\n');}
  catch(e) {
    const response=request.method==='tools/call'?{result:{content:[{type:'text',text:e.message}],isError:true}}:{error:{code:e.code||-32603,message:e.message}};
    output.write(JSON.stringify({jsonrpc:'2.0',id:request.id,...response})+'\n');
  }
});
return lines;
}
if(process.argv[1] && import.meta.url===pathToFileURL(process.argv[1]).href) serve();
