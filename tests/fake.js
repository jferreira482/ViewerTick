// Pretend YouTube and AWTRIX 3 clock on port 8141, and AWTRIX NG clock on port 8142, for the tests. Usage: node fake.js [milliseconds to live]
const http=require('http'),fs=require('fs');let v=136,log=[];const J=(r,c,o)=>{r.writeHead(c,{'Content-Type':'application/json'});r.end(JSON.stringify(o))};
const vid=(id)=>({LIVE0000001:{id,snippet:{title:'My live stream',liveBroadcastContent:'live'},liveStreamingDetails:{actualStartTime:'x',concurrentViewers:String(id==='LIVE0000001'?++v:v)}},ESCONDIDO01:{id,snippet:{title:'E',liveBroadcastContent:'live'},liveStreamingDetails:{actualStartTime:'x'}},ACABOU00001:{id,snippet:{title:'A',liveBroadcastContent:'none'},liveStreamingDetails:{actualStartTime:'x',actualEndTime:'y'}},NORMAL00001:{id,snippet:{title:'N',liveBroadcastContent:'none'}}})[id];
http.createServer((q,r)=>{const u=new URL(q.url,'http://x');let b='';q.on('data',d=>b+=d).on('end',()=>{
if(u.pathname.startsWith('/api/')){if(u.pathname==='/api/stats')return J(r,200,{bat:90,version:'0.98',uid:'awtrix_x',matrix:true});if(b)JSON.parse(b);log.push(q.method+' '+q.url+' '+b);fs.writeFileSync('clock.log',log.join('\n'));return J(r,200,{})}
const k=q.headers['x-goog-api-key'];if(u.search.includes('key='))return J(r,500,{});if(k==='quota')return J(r,403,{error:{errors:[{reason:'quotaExceeded'}]}});if(k==='desligada')return J(r,403,{error:{details:[{reason:'SERVICE_DISABLED'}]}});if(k!=='boa')return J(r,400,{error:{message:'API key not valid.'}});
if(u.pathname==='/yt/channels'){const h=u.searchParams.get('forHandle'),i=u.searchParams.get('id');return J(r,200,h==='@ninguem'?{pageInfo:{}}:{items:[{contentDetails:{relatedPlaylists:{uploads:h==='@parado'?'UUp':'UUx'}}}]})}
if(u.pathname==='/yt/playlistItems')return J(r,200,{items:(u.searchParams.get('playlistId')==='UUp'?['NORMAL00001']:['NORMAL00001','ACABOU00001','LIVE0000001']).map(x=>({contentDetails:{videoId:x}}))});
if(u.pathname==='/yt/videos')return J(r,200,{items:u.searchParams.get('id').split(',').map(x=>{const a=v,o=vid(x);v=x==='LIVE0000001'?a+1:a;return o}).filter(Boolean)});J(r,404,{})})}).listen(8141,'127.0.0.1');
// AWTRIX NG checks every request strictly: unknown keys are refused with 422, as on the real clock
const ngKeys=['draw','durationMs','lifetimeMs'],ngDraw=['pixel','line','rectFill','text'];
http.createServer((q,r)=>{const u=new URL(q.url,'http://x');let b='';q.on('data',d=>b+=d).on('end',()=>{
const m=q.method,p=u.pathname,bad=f=>J(r,422,{error:{code:'validationFailed',message:'unknown key',field:f}});
if(m==='GET'&&p==='/api/v1/version')return J(r,200,{version:'1.2.2'});
if(m==='GET'&&p==='/api/v1/device')return J(r,200,{version:'1.2.2',uid:'awtrix_ng',boardType:'awtrixng'});
const json=()=>{if(!(q.headers['content-type']||'').startsWith('application/json'))return J(r,415,{}),null;try{return JSON.parse(b)}catch(e){return J(r,400,{}),null}};
const done=()=>{log.push('NG '+m+' '+q.url+' '+b);fs.writeFileSync('clock.log',log.join('\n'));J(r,200,{})};
if(m==='PUT'&&p==='/api/v1/apps/pushed/viewertick'){const o=json();if(!o)return;for(const k in o)if(!ngKeys.includes(k))return bad(k);
for(const d of o.draw||[])if(!Array.isArray(d)||!ngDraw.includes(d[0]))return bad('draw');ng.app=true;return done()}
if(m==='PUT'&&p==='/api/v1/apps/active'){const o=json();if(!o)return;if(o.name!=='viewertick'||!ng.app)return J(r,404,{});return done()}
if(m==='DELETE'&&p==='/api/v1/apps/viewertick'){if(!ng.app)return J(r,404,{});ng.app=false;return done()}
J(r,404,{error:{code:'notFound'}})})}).listen(8142,'127.0.0.1');const ng={app:false};
setTimeout(()=>process.exit(),+process.argv[2]||60000);
