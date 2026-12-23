// Offline rear views of the CC0 Spectral GT RS. Node 24, no dependencies.
// Usage from project root: node Tools/BakeTraffic.cjs
// Only the pinned binary glTF's static triangle data is read. See ART-CREDITS.md.
const fs=require('node:fs'), zlib=require('node:zlib'), crypto=require('node:crypto');
const file=fs.readFileSync('Logs/ArtSource/spectral_gt_rs_game_ready.glb');
if (crypto.createHash('sha256').update(file).digest('hex')!==
    'e7b7f0d9de0c3bc3897c8134b1ceae5631b1da2690d336df18c3ea82e7238c73')
    throw Error('Unexpected Spectral GT RS source');
const end=20+file.readUInt32LE(12);
const g=JSON.parse(file.toString('utf8',20,end));
function read(i) {
    const a=g.accessors[i], v=g.bufferViews[a.bufferView];
    const T=a.componentType===5126?Float32Array:Uint16Array;
    if(v.byteStride || a.sparse) throw Error('Expected compact accessors');
    return new T(file.buffer,file.byteOffset+end+8+(v.byteOffset||0)+(a.byteOffset||0),
        a.count*(a.type==='VEC3'?3:1));
}
const batches=[];
function collect(id, parent) {
    const node=g.nodes[id], [i,j,k,w]=node.rotation||[0,0,0,1];
    const move=node.translation||[0,0,0], scale=node.scale||[1,1,1];
    function transform(p,n) {
        const [x,y,z]=p.map((x,c)=>n?x/scale[c]:x*scale[c]);
        const a=2*(j*z-k*y), b=2*(k*x-i*z), c=2*(i*y-j*x);
        const v=[x+w*a+j*c-k*b,y+w*b+k*a-i*c,z+w*c+i*b-j*a];
        return parent(n?v:v.map((s,l)=>s+move[l]),n);
    }
    for(const child of node.children||[]) collect(child,transform);
    if(node.mesh===undefined || /Badge|Headrest|Seat_|Cockpit|Plate_Text|Fender_Lip|Shoulder_Belt|Roof_Trim|Mirror|Rear_Windshield/.test(node.name)) return;
    for(const m of g.meshes[node.mesh].primitives) {
        const pos=read(m.attributes.POSITION), nor=read(m.attributes.NORMAL);
        const vertices=[];
        for(let l=0;l<pos.length;l+=3) {
            const normal=transform([nor[l],nor[l+1],nor[l+2]],true);
            const len=Math.hypot(...normal)||1;
            let [x,y,z]=transform([pos[l],pos[l+1],pos[l+2]],false);
            // Tuck the oversize wheels under the arches and widen the racing wing.
            if (/^(Front|Rear)_(Left|Right)/.test(node.name)) {
                x=Math.sign(x)*1.48+(x-Math.sign(x)*1.48)*.75;
                y*=.75;
                z*=.82;
            }
            if (/Wing/.test(node.name)) { z*=1.18; y+=.03; }
            if (/Tail_Light/.test(node.name)) { x-=.09; z*=1.08; y+=.04; }
            if (/Diffuser|Exhaust|Rear_Plate/.test(node.name)) y-=.075;
            if (/Exhaust/.test(node.name)) x-=.10;
            vertices.push([x,y,z,...normal.map(x=>x/len)]);
        }
        batches.push({vertices,indices:read(m.indices),material:m.material});
    }
}
for(const root of g.scenes[g.scene||0].nodes) collect(root,p=>p);
// New wraparound rear valance and raked rear glass, sampled in metres.
function body(rows,material) {
    const vertices=[],indices=[],steps=56;
    for(let row=0;row<rows.length;row++){
        const [y,x,w,sweep]=rows[row];
        const prev=rows[Math.max(0,row-1)], next=rows[Math.min(rows.length-1,row+1)];
        for(let j=0;j<=steps;j++){
            const u=j*2/steps-1, edge=u**4;
            const normalY=(next[1]-prev[1]+edge*(next[3]-prev[3]))/(next[0]-prev[0]);
            const normalZ=4*sweep*u**3/w;
            const a=vertices.length, b=a-steps-1;
            vertices.push([x+sweep*edge,y,w*u,-1,normalY,normalZ]);
            if(j && row) indices.push(b-1,a-1,b,b,a-1,a);
        }
    }
    batches.push({vertices,indices,material});
}
body([[.185,-2.48,.87,.23],[.215,-2.57,.94,.22],[.245,-2.54,.96,.25],
    [.32,-2.49,1,.35],[.465,-2.47,1.03,.36],[.52,-2.45,1.047,.39]],6);
body([[.42,-2.485,1.019,.32],[.47,-2.5,1.05,.34],[.51,-2.501,1.056,.38],
    [.535,-2.49,1.06,.4],[.626,-2.415,1.066,.41],[.81,-2.435,1.065,.43],
    [.882,-2.45,1.054,.41],[.944,-2.424,1.026,.39],[.992,-2.321,.974,.35],
    [1.006,-2.12,.885,.28],[1.034,-1.58,.842,.27]],0);
body([[.683,-2.492,.93,.108],[.78,-2.49,.963,.113],[.835,-2.493,.91,.103]],3);
body([[.993,-1.925,.864,.28],[1.13,-1.62,.842,.247],
    [1.37,-1.04,.737,.168],[1.419,-.806,.676,.156]],1);
body([[1.412,-.86,.725,.27],[1.454,-.7,.683,.239],[1.462,-.501,.669,.202]],0);
const count=8, tile=256, aa=2, size=tile*aa, width=tile*count;
const stride=width*4+1, image=Buffer.alloc(tile*stride);
const colors=g.materials.map(m=>m.pbrMetallicRoughness.baseColorFactor||[.013,.016,.022]);
colors[0]=[.84,.104,.014];
colors[5]=[.135,.026,.013];
function shade(x,y,z,h,m) {
    const norm=Math.hypot(x,y,z)||1;
    x/=norm; y/=norm; z/=norm;
    const sky=Math.max(0,.8*y-.35*x-.37*z);
    const rim=Math.pow(Math.max(0,-.14*x+.59*y-.79*z),12);
    const gloss=m===0||m===1||m===5;
    const highlight=(gloss ? .6 : .08)*Math.pow(Math.max(0,-.65*x+.73*y+.21*z),32);
    const reflected=gloss ? .26*Math.exp(-Math.abs(y-.38)*17):0;
    const occ=.2+.8*Math.min(1,Math.max(0,h*1.64));
    if(m===18) return [1,.012,.004];
    return colors[m].slice(0,3).map((c,i)=>Math.min(1,occ*(c*(.32+sky*.89)+
        (highlight+reflected)*[.61,.79,1][i]+rim*[1,.48,.23][i])));
}
const linearToByte=v=>Math.round(255*(v<.0031308?12.92*v:1.055*Math.pow(v,1/2.4)-.055));
for(let frame=0;frame<count;frame++) {
    const angle=(frame-3.5)*Math.PI/54, c=Math.cos(angle), s=Math.sin(angle);
    const zbuffer=new Float32Array(size*size).fill(Infinity), rgb=new Float32Array(size*size*4);
    for(const {vertices,indices,material} of batches) {
        const v=vertices.map(([x,y,z,nx,ny,nz])=>{
            const depth=12+(x+1.48)*c-z*s, f=12/depth;
            return [size*(.5+(z*c+(x+1.48)*s)*f/3.25),
                size*(.79-((y-1.37)*f+1.37)/3.25),depth,nx*c-nz*s,ny,nz*c+nx*s,y];
        });
        for(let n=0;n<indices.length;n+=3) {
            const A=v[indices[n]], B=v[indices[n+1]], C=v[indices[n+2]];
            const bx=B[0]-A[0],by=B[1]-A[1],cx=C[0]-A[0],cy=C[1]-A[1],det=bx*cy-by*cx;
            if(Math.abs(det)<1e-6) continue;
            const x0=Math.max(0,Math.floor(Math.min(A[0],B[0],C[0]))),x1=Math.min(size-1,Math.max(A[0],B[0],C[0]));
            const y0=Math.max(0,Math.floor(Math.min(A[1],B[1],C[1]))),y1=Math.min(size-1,Math.max(A[1],B[1],C[1]));
            for(let row=y0;row<=y1;row++) for(let col=x0;col<=x1;col++) {
                const x=col+.5-A[0],y=row+.5-A[1],u=(x*cy-y*cx)/det,vv=(bx*y-by*x)/det;
                if(u<0 || vv<0 || u+vv>1) continue;
                const mix=i=>A[i]*(1-u-vv)+B[i]*u+C[i]*vv;
                const loc=row*size+col, depth=mix(2);
                if(depth>=zbuffer[loc]) continue;
                zbuffer[loc]=depth;
                const tint=shade(mix(3),mix(4),mix(5),mix(6),material);
                rgb.set(tint,loc*4);
                rgb[loc*4+3]=1;
            }
        }
    }
    // Premultiplied linear RGB remains correct through the monitor's mip chain.
    for(let row=0;row<tile;row++) for(let col=0;col<tile;col++) for(let i=0;i<4;i++) {
        let value=0;
        for(let y=0;y<aa;y++) for(let x=0;x<aa;x++)
            value+=rgb[((row*aa+y)*size+col*aa+x)*4+i]/(aa*aa);
        image[row*stride+1+(frame*tile+col)*4+i]=i===3?Math.round(255*value):linearToByte(value);
    }
}
function word(i) {const b=Buffer.alloc(4);b.writeUInt32BE(i);return b;}
function chunk(name,data) {
    const block=Buffer.concat([Buffer.from(name),data]);
    return Buffer.concat([word(data.length),block,word(zlib.crc32(block))]);
}
const header=Buffer.concat([word(width),word(tile),Buffer.from([8,6,0,0,0])]);
const png=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),
    chunk('IDAT',zlib.deflateSync(image)),chunk('IEND',Buffer.alloc(0))]);
fs.writeFileSync('Assets/Club/Resources/SpectralGT.png',png);
console.log(batches.length,'primitives,',batches.reduce((n,b)=>n+b.indices.length/3,0),'triangles,',png.length,'bytes');
