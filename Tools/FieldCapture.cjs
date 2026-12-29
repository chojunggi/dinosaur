const fs=require('fs')
function read(id){
const [header,body]=fs.readFileSync("Logs/"+id+".bvh","utf8").split("MOTION")
let joints=[],stack=[]
for(let l of header.split('\n')){
let [op,...v]=l.trim().split(/\s+/)
if(['ROOT','JOINT','End'].includes(op)){
 let j={name:v[0],p:stack.at(-1)};if(op!='End')joints.push(j);stack.push(j)
}
if(op==='OFFSET')stack.at(-1).off=v.map(Number)
if(op==='}')stack.pop()
}
function rot([z,y,x],p){
 const c=Math.cos,s=Math.sin
 let [a,b,d]=p
 ;[b,d]=[b*c(x)-d*s(x),b*s(x)+d*c(x)]
 ;[a,d]=[a*c(y)+d*s(y),-a*s(y)+d*c(y)]
 return [a*c(z)-b*s(z),a*s(z)+b*c(z),d]
}
return body.trim().split('\n').slice(2).map(l=>{
let values=l.trim().split(/\s+/).map(Number)
let v=[]
for(let name of ['RightForeArm','RightHand','RightHandIndex1']){
let j=joints.find(j=>j.name===name),r=[0,0,0]
while(j.name!='Spine1'){
 let start=3+joints.indexOf(j)*3
 r=rot(values.slice(start,start+3).map(x=>x*Math.PI/180),r).map((x,i)=>x+j.off[i])
 j=j.p
}
v.push(...r)
}
return v
})
}
const hammer=read("62_07"),brush=read("15_11")

function track(a,start,end,step,cyclic){
 const rows=a.slice(start,end+1).filter((_,i)=>i%step===0).map(r=>[r[4],r[3],r[5],r[1],r[7]-r[4]])
 const samples=rows.map((row,j)=>row.map((v,k)=>v-(cyclic?1:.999)*(rows.at(-1)[k]-rows[0][k])*j/(rows.length-1)))
 let out=samples.map(row=>row.map((v,k)=>{
 const col=samples.map(r=>r[k]),min=Math.min(...col),max=Math.max(...col)
 const u=(v-min)/(max-min)
 return (cyclic?2*u-1:k===0||k===4?u:(v-col[0])/(max-min)).toFixed(5)+'f'
 }))
 return out.map(row=>'        new Sample('+row.join(',')+')').join(',\n')
}
fs.writeFileSync("Assets/DigLab/FieldCapture.cs",`// CMU Graphics Lab Motion Capture Database, NSF #0196217.
// Right wrist Y/X/Z, elbow height and index-base height relative to wrist.
// Run node Tools/FieldCapture.cjs from project root to regenerate from BVH.
namespace DigLab {
internal static class FieldCapture {
    internal struct Sample {
        internal float rise,side,depth,elbow,tilt;
        internal Sample(float y,float x,float z,float e,float t){
            rise=y;side=x;depth=z;elbow=e;tilt=t;
        }
    }
    static readonly Sample[] Hammer={
${track(hammer,559,581,1,false)}
    };
    static readonly Sample[] Wipe={
${track(brush,176,252,2,true)}
    };
    internal static Sample Read(bool brush,float phase){
        var data=brush?Wipe:Hammer;
        float f=UnityEngine.Mathf.Clamp01(phase)*(data.Length-1);
        int i=System.Math.Min((int)f,data.Length-2);
        var a=data[i];var b=data[i+1];float t=f-i;
        return new Sample(a.rise+(b.rise-a.rise)*t,a.side+(b.side-a.side)*t,
            a.depth+(b.depth-a.depth)*t,a.elbow+(b.elbow-a.elbow)*t,a.tilt+(b.tilt-a.tilt)*t);
    }
}
}
`)

