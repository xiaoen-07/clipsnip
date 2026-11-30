import assert from 'node:assert/strict';
import {spawn} from 'node:child_process';
import {createInterface} from 'node:readline';
import {writeFile} from 'node:fs/promises';
import {fileURLToPath} from 'node:url';
const server=spawn(process.execPath,[fileURLToPath(new URL('../plugins/clip-snip/server.mjs',import.meta.url))],{stdio:['pipe','pipe','inherit'],windowsHide:true});
let next=0;const pending=new Map();const log=[];
const lines=createInterface({input:server.stdout});
lines.on('line',line=>{const message=JSON.parse(line);const task=pending.get(message.id);if(task){pending.delete(message.id);clearTimeout(task.timer);message.error?task.reject(new Error(message.error.message)):task.resolve(message.result);}});
function rpc(method,params={}){const id=++next;return new Promise((resolve,reject)=>{const timer=setTimeout(()=>reject(new Error('RPC timeout: '+method)),15000);pending.set(id,{resolve,reject,timer});server.stdin.write(JSON.stringify({jsonrpc:'2.0',id,method,params})+'\n');});}
function pass(label){log.push('PASS: '+label);console.log(log.at(-1));}
try{
  const init=await rpc('initialize',{protocolVersion:'2025-11-25',capabilities:{},clientInfo:{name:'verification',version:'1'}});assert(init.capabilities.tools);pass('MCP initialization');
  const {tools}=await rpc('tools/list');assert.equal(tools.length,4);assert(tools.find(t=>t.name==='open_screenshot')._meta['openai/ui'].entrypoints.some(e=>e.type==='global'));pass('sidebar and conversation entrypoints advertised');
  assert(tools.find(t=>t.name==='capture_region')._meta.ui.visibility.every(v=>v==='app'));pass('capture restricted to explicit app interaction');
  const page=await rpc('resources/read',{uri:'ui://clipsnip/sidebar.html'});assert(page.contents[0].text.includes('框选截图'));assert.equal(page.contents[0].mimeType,'text/html;profile=mcp-app');pass('sidebar UI resource served');
  const opened=await rpc('tools/call',{name:'open_screenshot',arguments:{}});assert(!opened.isError,opened.content?.[0]?.text);assert(opened.structuredContent.sidebar);assert(opened.structuredContent.registered);pass('real desktop helper connected; sidebar mode; hotkey registered');
  const state=await rpc('tools/call',{name:'screenshot_status',arguments:{}});assert.equal(state.structuredContent.hotkey,opened.structuredContent.hotkey);pass('existing shortcut preserved: '+state.structuredContent.hotkey);
  const invalid=await rpc('tools/call',{name:'not_a_tool',arguments:{}});assert(invalid.isError);pass('unknown tool rejected');
  if(process.env.CLIPSNIP_TEST_REPORT) await writeFile(process.env.CLIPSNIP_TEST_REPORT,log.join('\n')+'\n');
}finally{server.stdin.end();server.kill();lines.close();}
