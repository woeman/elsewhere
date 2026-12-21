// 99.3 interior. Coordinates are in the same exaggerated scale as the original dish and fascia.
import * as T from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
export function buildBooth(base) {
  const fixed=new T.Group(), V=(x=0,y=0,z=0)=>new T.Vector3(x,y,z), TAU=2*Math.PI;
  const mat=(c,emit=.38,metal=.25,rough=.61)=>new T.MeshStandardMaterial({
    color:c,emissive:c,emissiveIntensity:emit,roughness:rough,metalness:metal,side:T.DoubleSide
  });
  const lit=(c,e=1.9)=>new T.MeshBasicMaterial({color:new T.Color(c).multiplyScalar(e),side:T.DoubleSide});
  const walnut=mat(0x633721),gold=mat(0xc99453,.52,.63,.3),iron=mat(0x21232c),
    cherry=mat(0x973e2d),leather=mat(0x8f3924,.44,.11,.51),cream=mat(0xffe2ae,.67),
    green=mat(0x42a499,.86,.12,.19),black=mat(0x12121a,.24,.28,.3),
    grooved=mat(0x303142,.27,.49,.22),paprika=mat(0xef5038,.9),
    honey=lit(0xffb04b,2.35),aqua=lit(0x6aeadd,2.05),red=lit(0xe11713,1.63),
    neon=lit(0xffedd0,4.5),wall=mat(0x3a2120,.64),plum=mat(0x5c2440),
    orange=mat(0xd56b37,.62),linen=mat(0xddad76,.76),jade=mat(0x1e4f4f,.52),
    smoke=lit(0xffe6c3,1.3);
  smoke.transparent=true;smoke.opacity=.52;smoke.depthWrite=false;
  const parts=(parent,x,y,z)=>{const g=new T.Group();g.position.set(x,y,z);parent.add(g);return g};
  function mesh(q,geo,m,x=0,y=0,z=0){let o=new T.Mesh(geo,m);o.position.set(x,y,z);q.add(o);return o}
  const box=(g,m,x,y,z,w,h,d)=>mesh(g,new T.BoxGeometry(w,h,d),m,x,y,z);
  const ball=(g,m,x,y,z,r)=>mesh(g,new T.SphereGeometry(r,16,10),m,x,y,z);
  function rod(g,m,a,b,r,r2=r,n=12){
    const h=b.clone().sub(a),o=mesh(g,new T.CylinderGeometry(r2,r,h.length(),n),m);
    o.position.lerpVectors(a,b,.5);o.quaternion.setFromUnitVectors(V(0,1,0),h.normalize());return o
  }
  function ring(g,m,x,y,z,r,t,flat=false){
    const o=mesh(g,new T.TorusGeometry(r,t,6,48),m,x,y,z);if(flat)o.rotation.x=Math.PI/2;return o
  }
  function pipe(g,m,coords,r){
    const c=new T.CatmullRomCurve3(coords.map(p=>V(...p)));
    return mesh(g,new T.TubeGeometry(c,Math.max(12,coords.length*4),r,7,false),m);
  }
  // Wooden slats, backlit alcoves and LPs.
  box(fixed,wall,0,7,-10,75,22,1);
  for(let k=-34;k<=34;k++){
    box(fixed,Math.abs(k)%6===0?gold:walnut,k,7,-9.35,.48,21,.48);
  }
  for(const s of [-1,1]){
    box(fixed,walnut,28*s,7,1,16,21,12);
    for(const y of [-2,4,10,16])box(fixed,gold,28*s,y,7.1,15.5,.25,.5);
    for(let r=0;r<3;r++){
      for(let j=0;j<18;j++){
        let h=4.35+Math.cos(6.7*j+r)*.34;
        box(fixed,[cherry,jade,black,linen,orange,black,plum][(j+7*r+3*r*r)%7],
          28*s-6.9+j*.79,-1.7+6*r+h/2,7.5,.69,h,.85);
      }
      box(fixed,honey,28*s,3.47+r*6,7.5,14.5,.11,.34);
    }
  }
  box(fixed,gold,0,16.4,-8.2,54,.38,2);
  box(fixed,honey,0,16.12,-7.9,53,.2,.8);
  box(fixed,walnut,0,-3.75,8,74,.5,30);
  for(let j=0;j<8;j++)box(fixed,wall,0,-3.42,-6+j*4,74,.06,.1);
  // Rectangular red lens with bent cream neon tubing. Geometry stays readable without a font.
  const sign=parts(fixed,5,11.45,-4);
  box(sign,black,0,0,-.38,17.5,5.44,1.8);
  box(sign,gold,0,0,.58,17.2,5.18,.42);box(sign,red,0,0,.87,16.77,4.77,.35);
  for(let x of [-7.87,7.87])for(let y of [-1.82,1.82])ball(sign,gold,x,y,1.08,.125);
  function stroke(pts){
    for(let j=1;j<pts.length;j++)rod(sign,neon,V(...pts[j-1],1.09),V(...pts[j],1.09),.19);
    for(const [x,y] of pts)ball(sign,neon,x,y,1.09,.19);
  }
  stroke([[-6.85,-.9],[-6.85,.9],[-6.38,1.4],[-5.25,1.4],[-4.84,.9],[-4.84,-.9],[-5.25,-1.4],[-6.38,-1.4],[-6.85,-.9]]);
  stroke([[-3.85,-1.4],[-3.85,1.4],[-1.88,-1.4],[-1.88,1.4]]);
  stroke([[.12,-1.4],[1.1,1.4],[1.33,1.4],[2.27,-1.4]]);stroke([[.52,-.37],[1.95,-.37]]);
  stroke([[3.32,-1.4],[3.32,1.4]]);
  stroke([[4.57,-1.4],[4.57,1.4],[6.24,1.4],[6.72,1],[6.72,.32],[6.27,-.06],[4.57,-.06]]);
  stroke([[5.77,-.06],[6.9,-1.4]]);
  // Empty ribbed swivel chair, padded arms, polished spindle and a five-caster base.
  // Rounded leather pads with a flatter face and softly curved edges.
  function pad(g,x,y,z,w,h,d){
    const geo=new T.SphereGeometry(1,32,20),v=geo.attributes.position;
    const shape=(a,t)=>Math.sign(a)*Math.pow(Math.abs(a),t);
    for(let i=0;i<v.count;i++) v.setXYZ(i,shape(v.getX(i),.64)*w,shape(v.getY(i),.54)*h,shape(v.getZ(i),.61)*d);
    geo.computeVertexNormals();
    mesh(g,geo,leather,x,y,z);
  }
  const seat=parts(fixed,-10.6,0,8.3);seat.rotation.y=.41;
  rod(seat,iron,V(0,-3.1,0),V(0,.05,0),.51,.66);
  rod(seat,gold,V(0,-1.92,0),V(0,-.36,0),.31);
  for(let i=0;i<5;i++){
    const a=i*TAU/5,x=3.85*Math.cos(a),z=3.85*Math.sin(a);
    rod(seat,iron,V(0,-2,0),V(x,-2.68,z),.31,.21);ball(seat,black,x,-3.01,z,.42);
  }
  box(seat,iron,0,-.1,0,8.1,.67,6.6);
  pad(seat,0,.66,.4,4.44,.92,3.68);
  for(let s of [-1,1]){
    pipe(seat,gold,[[s*3.5,.3,1.9],[s*4.63,1.1,1.8],[s*4.63,3.4,1.8],[s*4.63,3.4,-2.6],[s*4,1,-3]],.19);
    box(seat,leather,s*4.63,3.47,-.41,.96,.64,5);
    rod(seat,gold,V(s*3.5,0,-2.8),V(s*3.1,8,-4.37),.23);
  }
  const back=parts(seat,0,5.92,-3.4);back.rotation.x=-.18;
  pad(back,0,-.32,-.48,4.57,5.14,.93);
  for(let k=0;k<8;k++)pad(back,0,1.16*k-4.1,.14,4.3-.018*(k-3.4)**2,.65,.75);
  for(let s of [-1,1])for(let k of [-.62,1.7])ball(back,gold,s*1.75,k,.89,.145);
  // Curved desk lamp and ribbed copper shade.
  rod(fixed,iron,V(-19,-3,1),V(-19,11.9,1),.23);
  pipe(fixed,gold,[[-19,9,1],[-19,12,1],[-17,14,2],[-14.8,14,3],[-14,13,3]],.23);
  rod(fixed,orange,V(-14,11.6,3),V(-14,13.3,3),2.13,.59,28);
  ring(fixed,gold,-14,11.59,3,2.13,.12,true);ball(fixed,honey,-14,11.44,3,1).scale.set(1.74,.45,1.74);
  // Turntable plinth and full console, coffee on the left within reach of the chair.
  box(fixed,iron,8,-1.6,10,26,3.65,14);
  box(fixed,walnut,8,.4,10,27,.85,15);
  box(fixed,gold,8,.73,17.6,26.8,.22,.24);
  box(fixed,jade,8,-1.56,17.11,25.4,2.66,.54);
  for(let i=0;i<19;i++){
    box(fixed,black,i*1.29-3.6,-1.32,17.45,.6,1.22,.22);
    box(fixed,i%4?honey:aqua,i*1.29-3.6,-1.65+.36*Math.sin(i),17.61,.51,.25,.16);
  }
  const vinyl=parts(base,10.7,3.64,10.98);vinyl.rotation.x=.40;
  const spin=parts(vinyl,0,0,0);spin.name='LP • 33⅓ rpm';
  box(vinyl,walnut,0,-.94,0,13.8,1.16,12.6);box(vinyl,iron,0,-.31,0,13.3,.28,12);
  rod(vinyl,gold,V(0,-.35,0),V(0,-.02,0),5.52,5.52,64);
  rod(spin,black,V(0,-.03,0),V(0,.09,0),5.44,5.44,72);
  for(let r=2.18;r<=5.35;r+=.33)ring(vinyl,grooved,0,.094,0,r,.038,true);
  rod(spin,paprika,V(0,.09,0),V(0,.14,0),1.96,1.96,48);
  ring(spin,cream,0,.145,0,1.7,.045,true);
  box(spin,cream,0,.151,-.95,1.86,.04,.49);
  box(spin,black,0,.152,.73,1.21,.04,.14);
  rod(vinyl,gold,V(0,.15,0),V(0,.51,0),.22);
  rod(vinyl,iron,V(5.6,-.41,-4.5),V(5.6,1.44,-4.5),.6);
  pipe(vinyl,cream,[[5.6,1.4,-4.5],[5.6,1.03,-.55],[4.88,.83,1.18],[3.56,.59,1.66]],.126);
  box(vinyl,paprika,3.34,.46,1.68,1,.52,.79);
  for(let i=0;i<4;i++)box(vinyl,i===1?honey:gold,-6.12,.01,4-i*.92,.72,.22,.5);
  // Thick green ceramic cup, coffee surface, handle and three animated wisps.
  const cup=parts(fixed,-1.05,.93,13.74);
  rod(cup,cream,V(0,-.1,0),V(0,.16,0),2.52,2.35,42);
  rod(cup,green,V(0,.14,0),V(0,3.55,0),1.42,1.78,48);
  rod(cup,wall,V(0,3.56,0),V(0,3.61,0),1.6,1.6,48);
  ring(cup,cream,0,3.59,0,1.7,.126,true);
  ring(cup,green,-1.77,1.96,.21,1.08,.255);
  ring(cup,cream,0,2.97,0,1.721,.08,true);
  const vapour=[];
  for(let i=0;i<3;i++){
    let strand=parts(base,-1.55+i*.56,4.65,13.65);strand.name='Rising steam';
    pipe(strand,smoke,[[0,0,0],[.22,1,0],[-.24,1.96,0],[-.12,2.84,0],[.18,3.44,0]],.057);
    vapour.push(strand);
  }
  // Brass microphone on an articulated boom beside the vacant seat.
  rod(fixed,gold,V(-4.6,1,7),V(-4.6,7,7),.17);
  rod(fixed,iron,V(-4.6,6.8,7),V(-7.1,8.3,10.8),.21);
  ball(fixed,gold,-4.6,6.8,7,.48);
  ball(fixed,iron,-7.05,7.1,10.82,1).scale.set(.83,1.66,.82);
  for(let j=0;j<7;j++)ring(fixed,gold,-7.05,6.14+j*.31,10.82,.81-.023*(j-3)**2,.076,true);
  // Keep the fixed furniture batched. Only the record, steam and indicator lights animate.
  const batches=new Map();fixed.updateMatrixWorld(true);
  fixed.traverse(obj=>{
    if(!obj.isMesh)return;
    const g=obj.geometry.index?obj.geometry.toNonIndexed():obj.geometry;
    g.applyMatrix4(obj.matrixWorld);
    if(!batches.has(obj.material))batches.set(obj.material,[]);
    batches.get(obj.material).push(g);
    if(g!==obj.geometry)obj.geometry.dispose();
  });
  for(const [m,geos] of batches){mesh(base,mergeGeometries(geos),m);geos.forEach(g=>g.dispose())}
  const light=new T.PointLight(0xffb662,550,47,1.7);
  light.position.set(-10.5,12,13);base.add(light);
  const spill=new T.PointLight(0xff421d,225,35,1.6);
  spill.position.set(5,10.2,.4);base.add(spill);
  return function animate(t){
    spin.rotation.y=-t*TAU*33.333/60;
    vapour.forEach((s,i)=>{
      const k=t*(1.2+i*.23)+i*2.07;
      s.position.y=4.66+.32*(1+Math.sin(k*1.76));
      s.scale.y=1+.24*Math.sin(k);s.rotation.z=.17*Math.sin(.8*k);s.rotation.y=.64*Math.sin(1.34*k);
    });
    red.color.set(0xe71b16).multiplyScalar(1.65+.065*Math.sin(t*5));
  };
}

