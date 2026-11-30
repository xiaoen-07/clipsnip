import test from 'node:test';
import assert from 'node:assert/strict';
import {PassThrough} from 'node:stream';
import {dispatch,serve} from '../plugins/clip-snip/server.mjs';

test('advertises sidebar entrypoints and keeps capture outside model tools',async()=>{
  const result=await dispatch('tools/list');
  const open=result.tools.find(t=>t.name==='open_screenshot');
  assert.deepEqual(open._meta['openai/ui'].entrypoints,[{type:'global'},{type:'thread'}]);
  for(const name of ['capture_region','configure_hotkey']) assert.deepEqual(result.tools.find(t=>t.name===name)._meta.ui.visibility,['app']);
});
test('serves the referenced UI without a local disk path in HTML',async()=>{
  const {resources}=await dispatch('resources/list');
  const {contents}=await dispatch('resources/read',{uri:resources[0].uri});
  assert.equal(contents[0].mimeType,'text/html;profile=mcp-app');
  assert.match(contents[0].text,/框选截图/);
  assert.doesNotMatch(contents[0].text,/[A-Z]:[\\/]/);
  await assert.rejects(dispatch('resources/read',{uri:'file:///not-a-ui'}),/Unknown UI resource/);
});
test('rejects unknown tools and invalid arguments before touching the desktop',async()=>{
  await assert.rejects(dispatch('tools/call',{name:'unknown'}),/Unknown tool/);
  await assert.rejects(dispatch('tools/call',{name:'capture_region',arguments:{path:'anything'}}),/no arguments/);
  await assert.rejects(dispatch('not-a-method'),error=>error.code===-32601);
});
test('malformed JSON and invalid envelopes do not terminate stdio service',async()=>{
  const input=new PassThrough(),output=new PassThrough();let text='';output.on('data',data=>{text+=data;});const reader=serve(input,output);
  input.write('{\nnull\n{"jsonrpc":"2.0","id":7,"method":"ping"}\n');
  await new Promise(resolve=>setTimeout(resolve,30));
  const replies=text.trim().split('\n').map(JSON.parse);
  assert.equal(replies[0].error.code,-32700);assert.equal(replies[1].error.code,-32600);assert.deepEqual(replies[2],{jsonrpc:'2.0',id:7,result:{}});
  input.end();reader.close();
});
