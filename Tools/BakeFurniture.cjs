// Offline build. Run "node ../../Tools/BakeFurniture.cjs" from Logs/ArtSource.
// Input is the Poly Haven 1K glTF + buffers and maps in Props, verified against API manifests.
const fs=require("node:fs");
const path=require("node:path");
const crypto=require("node:crypto");
const dest="../../Assets/Club/Resources/Furniture";
fs.mkdirSync(dest,{recursive:true});
function data(file){
    const bytes=fs.readFileSync(path.join("Props",path.basename(file.url)));
    if(bytes.length!==file.size || crypto.createHash("md5").update(bytes).digest("hex")!==file.md5)
        throw Error("Input differs from Poly Haven manifest");
    return bytes;
}
for(const id of ["modern_arm_chair_01","potted_plant_04"]){
    const record=JSON.parse(fs.readFileSync(id+".manifest.json")).gltf["1k"].gltf;
    const model=JSON.parse(data(record));
    const buf=data(record.include[id+".bin"]);
    function channel(index,n){
        const a=model.accessors[index], v=model.bufferViews[a.bufferView];
        const offset=(a.byteOffset||0)+(v.byteOffset||0);
        const type={5123:Uint16Array,5125:Uint32Array,5126:Float32Array}[a.componentType];
        if(!type || v.byteStride || v.buffer!==0) throw Error("Unhandled stream");
        return new type(buf.buffer,buf.byteOffset+offset,a.count*n);
    }
    const groups=model.materials.map(()=>({verts:[],faces:[]}));
    for(const node of model.nodes){
        if(node.matrix||node.translation||node.rotation||node.scale) throw Error("Expected baked transforms");
        for(const p of model.meshes[node.mesh].primitives){
            const a=p.attributes,g=groups[p.material],base=g.verts.length/8;
            const x=channel(a.POSITION,3),n=channel(a.NORMAL,3),uv=channel(a.TEXCOORD_0,2);
            const ix=channel(p.indices,1);
            for(let i=0;i<x.length/3;i++)
                g.verts.push(x[3*i],x[3*i+1],x[3*i+2],n[3*i],n[3*i+1],n[3*i+2],uv[2*i],1-uv[2*i+1]);
            for(const i of ix) g.faces.push(i+base);
        }
    }
    for(let i=0;i<groups.length;i++){
        const key=model.materials[i].name;
        const {verts,faces}=groups[i];
        const result=Buffer.concat([Buffer.from(new Uint32Array([verts.length/8,faces.length]).buffer),
            Buffer.from(new Float32Array(verts).buffer),Buffer.from(new Uint32Array(faces).buffer)]);
        fs.writeFileSync(path.join(dest,key+".bytes"),result);
        console.log(key,verts.length/8,faces.length/3);
        for(const suffix of ["diff","nor_gl"]){
            const name=key+"_"+suffix+"_1k.jpg";
            const file=path.join(dest,name);
            fs.writeFileSync(file,data(record.include["textures/"+name]));
            if(fs.existsSync(file+".meta")) continue;
            const template=fs.readFileSync(dest+"/../Surfaces/denim_fabric_"+suffix+"_1k.jpg.meta","utf8");
            fs.writeFileSync(file+".meta",template.replace(/guid: [a-f0-9]+/,"guid: "+crypto.randomUUID().replaceAll("-","")));
        }
    }
}
