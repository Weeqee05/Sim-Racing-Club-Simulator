// Offline CC0 data converter. Run node ../../Tools/BakeDriver.cjs in Logs/ArtSource.
// Supply the MakeHuman hm08 OBJ, target, rig and system clothing listed in ART-CREDITS.md.
const fs=require("node:fs");
const read=p=>fs.readFileSync(p,"utf8").trim().split(/\r?\n/);
const variant=Number(process.argv[2]??0);
const [out,suit,hair,brow]=[
    ["Driver","male_casualsuit01","short02","eyebrow001"],
    ["Rider","male_casualsuit03","short01","eyebrow002"],
    ["Coach","male_casualsuit05","short04","eyebrow002"]
][variant];
const base=read("base.obj");
const verts=base.filter(s=>s.startsWith("v ")).map(s=>s.trim().split(/\s+/).slice(1,4).map(Number));
for(const line of read("caucasian-male-young.target")) if(/^\d/.test(line)){
    const [id,...v]=line.trim().split(/\s+/).map(Number);
    for(let i=0;i<3;i++) verts[id][i]+=v[i];
}
const rig=JSON.parse(fs.readFileSync("default.mhskel"));
const joint=(name,end="head")=>{
    let ids=rig.joints[rig.bones[name][end]];
    return [0,1,2].map(i=>ids.reduce((sum,v)=>sum+verts[v][i],0)/ids.length);
};
const sum=(a,b)=>a.map((v,i)=>v+b[i]);
const mul=(a,s)=>a.map(v=>v*s);
const diff=(a,b)=>sum(a,mul(b,-1));
const cross=([x,y,z],[u,v,w])=>[y*w-z*v,z*u-x*w,x*v-y*u];
const unit=a=>mul(a,1/(Math.hypot(...a)||1));
const zero=[0,0,0];
const bind=[[mul(sum(joint("upperleg01.L"),joint("upperleg01.R")),.5),zero],
    [joint("head"),zero]];
for(const side of [".R",".L"]){
    const at=name=>joint(name+side);
    const elbow=at("lowerarm01"), wrist=at("wrist"), palm=at("finger3-1");
    const knee=at("lowerleg01"), ankle=at("foot");
    bind.push([elbow,at("upperarm01")],[wrist,elbow],[palm,wrist,at("finger1-2")],
              [knee,at("upperleg01")],[ankle,knee],[ankle,zero]);
}
bind.push([joint("eye.R"),zero],[joint("eye.L"),zero]);
for(const side of [".R",".L"])
    for(let finger=1;finger<=5;finger++)
        for(let segment=1;segment<=3;segment++){
            const name="finger"+finger+"-"+segment+side;
            bind.push([joint(name),joint(name,"tail")]);
        }
function bone(name){
    const side=name.endsWith(".L")?8:2;
    if(/^upperarm/.test(name)) return side;
    if(/^lowerarm/.test(name)) return side+1;
    const finger=name.match(/^finger(\d)-(\d)/);
    if(finger) return 16+(side===8?15:0)+(finger[1]-1)*3+Number(finger[2])-1;
    if(/^(wrist|metacarpal)/.test(name)) return side+2;
    if(/^upperleg/.test(name)) return side+3;
    if(/^lowerleg/.test(name)) return side+4;
    if(/^(foot|toe)/.test(name)) return side+5;
    if(/^(pelvis|spine|breast|clavicle|root|shoulder|neck01)/.test(name)) return 0;
    return 1;
}
const weights=verts.map(()=>new Float64Array(bind.length));
for(const [name,pairs] of Object.entries(JSON.parse(fs.readFileSync("default_weights.mhw")).weights))
    for(const [v,w] of pairs) weights[v][bone(name)]+=w;

// Sculpt in decimetres around the head pivot before wrapping hair and brows.
// The eyes, neck seam and rig pivots remain in the same space for every driver.
if(variant){
    const bell=t=>Math.exp(-t*t);
    for(const p of verts){
        const [x,y,z]=diff(p,bind[1][0]);
        if(y< -1.05 || y>.8 || z<.05 || Math.abs(x)>1) continue;
        const front=Math.min(1,(z-.05)*2);
        const jaw=bell((y+.42)/.35)*front;
        const cheeks=bell((y-.03)/.22)*bell((Math.abs(x)-.46)/.28)*front;
        const nose=bell(x/.15)*bell((y-.08)/.19)*front;
        p[0]+=x*(variant===1?.062*jaw+.06*cheeks+.21*nose:.125*jaw-.028*cheeks);
        p[1]+=jaw*(variant===1?.035:-.031);
        p[2]+=variant===1?.029*jaw-.046*nose:.067*jaw+.026*nose;
    }
}
const hidden=new Set();
function fit(name){
    const lines=read(name+".mhclo").map(s=>s.trim().split(/\s+/));
    const scale=[..."xyz"].map((axis,i)=>{
        const [,a,b,len]=lines.find(row=>row[0]===axis+"_scale");
        return Math.abs(verts[a][i]-verts[b][i])/len;
    });
    const start=lines.findIndex(row=>row[0]==="verts")+1;
    const end=lines.findIndex(row=>row[0]==="delete_verts");
    if(end>=0) for(const row of lines.slice(end+1)){
        for(let j=0;j<row.length;j++){
            const a=Number(row[j]);
            let b=a;
            if(row[j+1]==="-") { b=Number(row[j+2]); j+=2; }
            for(let id=a;id<=b;id++) hidden.add(id);
        }
    }
    const positions=[],influences=[];
    for(const row of lines.slice(start,end<0?undefined:end)){
        if(!/^\d/.test(row[0])) continue;
        const r=row.map(Number), direct=r.length===1;
        let p=direct?zero:scale.map((s,i)=>s*r[6+i]);
        const w=new Float64Array(bind.length);
        for(let j=0;j<(direct?1:3);j++){
            const id=r[j], factor=direct?1:r[j+3];
            p=sum(p,mul(verts[id],factor));
            weights[id].forEach((v,k)=>w[k]+=factor*v);
        }
        if(name==="low-poly"||name===hair||name===brow){
            w.fill(0);
            w[name==="low-poly"?(p[0]<0?14:15):1]=1;
        }
        positions.push(p);
        influences.push(w);
    }
    return {source:read(name+".obj"),positions,influences,name};
}
const parts=[suit,"shoes04",hair,brow,"low-poly"].map(fit);
parts.unshift({source:base.slice(0,base.indexOf("g helper-tights")),positions:verts,influences:weights,name:"skin"});
const output=Buffer.alloc(8000000);
let at=0;
const int=n=>at=output.writeInt32LE(n,at);
function floats(v){
    for(const f of v){
        if(!Number.isFinite(f)) throw new Error("Invalid stream");
        at=output.writeFloatLE(f,at);
    }
}
int(0x50494c32);
for(const [a,b,c=zero] of bind){
    floats(mul(a,.1)); floats(mul(b,.1)); floats(mul(c,.1));
}
for(const {source,positions,influences,name} of parts){
    const uv=source.filter(s=>s.startsWith("vt ")).map(s=>s.split(/\s+/).slice(1,3).map(Number));
    const normals=positions.map(()=>zero), remap=new Map(), triangles=[];
    for(const s of source){
        if(!s.startsWith("f ")) continue;
        const face=s.trim().split(/\s+/).slice(1);
        const ids=face.map(x=>parseInt(x)-1);
        if(name==="skin" && (ids.every(id=>hidden.has(id)) || ids.every(id=>verts[id][1]<-4))) continue;
        const corners=face.map(key=>{
            if(!remap.has(key)) remap.set(key,remap.size);
            return remap.get(key);
        });
        for(let i=2;i<ids.length;i++){
            const a=ids[0],b=ids[i-1],c=ids[i];
            const n=cross(diff(positions[b],positions[a]),diff(positions[c],positions[a]));
            for(const id of [a,b,c]) normals[id]=sum(normals[id],n);
            triangles.push(corners[0],corners[i-1],corners[i]);
        }
    }
    console.log(name,remap.size,triangles.length/3);
    int(remap.size);
    for(const key of remap.keys()){
        const [id,t]=key.split("/").map(v=>Number(v)-1);
        const links=Array.from(influences[id],(w,i)=>[i,Math.max(0,w)]).sort((a,b)=>b[1]-a[1]).slice(0,4);
        const total=links.reduce((s,[,w])=>s+w,0);
        floats(mul(positions[id],.1)); floats(unit(normals[id])); floats(uv[t]);
        for(const [b] of links) output[at++]=b;
        floats(links.map(([,w])=>w/total));
    }
    int(triangles.length);
    for(const i of triangles) int(i);
}
fs.writeFileSync("../../Assets/Club/Resources/Pilot/"+out+".bytes",output.subarray(0,at));
