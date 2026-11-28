// Decode existing approved frontend assets read-only, offline, using its installed
// Playwright Chromium codecs. Write only under the backend development directory.
const fs=require('node:fs'),path=require('node:path');
const [frontend,destination]=process.argv.slice(2);
const {chromium}=require(path.join(frontend,'node_modules','playwright'));
const sources=['home/demo-rice-0.webp','home/buy-0.webp','home/buy-1.webp','home/buy-2.webp','home/fruit-0.webp','home/search-1.webp','home/seller-0.webp','home/storefront-hero.webp','icon-192.png'];
function strictPng(bytes){
  const chunks=[bytes.subarray(0,8)];let p=8;
  while(p<bytes.length){const n=bytes.readUInt32BE(p),type=bytes.toString('ascii',p+4,p+8);if(['IHDR','IDAT','IEND'].includes(type))chunks.push(bytes.subarray(p,p+n+12));p+=n+12;}
  return Buffer.concat(chunks);
}
(async()=>{
 const candidates=[path.join(process.env['ProgramFiles(x86)']||'C:/Program Files (x86)','Microsoft/Edge/Application/msedge.exe'),path.join(process.env.ProgramFiles||'C:/Program Files','Google/Chrome/Application/chrome.exe')];
 const executablePath=candidates.find(p=>fs.existsSync(p));
 const browser=await chromium.launch({headless:true,...(executablePath?{executablePath}:{})});
 try {const page=await browser.newPage();await page.route('**/*',route=>route.abort());
  for(let i=0;i<sources.length;i++){
   const filename=path.join(destination,String(i).padStart(2,'0')+'.png');if(fs.existsSync(filename))continue;
   const source=fs.readFileSync(path.join(frontend,'public',sources[i]));
   const result=await page.evaluate(async({bytes,type})=>{const image=new Image();image.src=`data:${type};base64,${bytes}`;await image.decode();const canvas=document.createElement('canvas');canvas.width=192;canvas.height=192;const ctx=canvas.getContext('2d');ctx.fillStyle='#f4f4ee';ctx.fillRect(0,0,192,192);const ratio=Math.min(192/image.width,192/image.height);ctx.drawImage(image,(192-image.width*ratio)/2,(192-image.height*ratio)/2,image.width*ratio,image.height*ratio);return canvas.toDataURL('image/png').split(',')[1];},{bytes:source.toString('base64'),type:sources[i].endsWith('.webp')?'image/webp':'image/png'});
   fs.writeFileSync(filename,strictPng(Buffer.from(result,'base64')));
  }
  fs.writeFileSync(path.join(destination,'sources.json'),JSON.stringify({syntheticUsage:true,readOnlySources:sources},null,2));
  console.log('Prepared nine local PNG sample assets; no frontend files modified or external images downloaded.');
 }finally{await browser.close();}
})().catch(error=>{console.error('Local PNG conversion failed:',error.message);process.exitCode=1;});
