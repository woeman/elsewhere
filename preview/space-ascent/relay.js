// A static, optional stop on the outbound heading. Geometry is local to this portal.
// The beacon, vinyl and rising steam animate. Never write to flight state.
import * as T from 'three';
import { buildBooth } from './booth.js';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
export const PIRATE = 99.3;
const V = (x=0,y=0,z=0)=> new T.Vector3(x,y,z);
const tau = 2*Math.PI;
const basic = (c,k=1)=>new T.MeshBasicMaterial({color:new T.Color(c).multiplyScalar(k),side:T.DoubleSide});
function texture(w,h,draw){
  const c=document.createElement('canvas'); c.width=w;c.height=h;
  draw(c.getContext('2d'),w,h);
  const tx=new T.CanvasTexture(c); tx.colorSpace=T.SRGBColorSpace;
  tx.anisotropy=4; return tx;
}
function finish(col,wear=1){
  const map=texture(512,256,(g,w,h)=>{
    g.fillStyle=col;g.fillRect(0,0,w,h);
    let seed=514;const rand=()=>((seed=seed*16807%2147483647)/2147483647);
    for(let i=0;i<2100;i++){
      let x=rand()*w,y=rand()*h;
      g.fillStyle=rand()<.28?'#fff4ce':'#48231a';g.globalAlpha=(.05+rand()*.28)*wear;
      g.fillRect(x,y,1+rand()*10,1+rand()*2);
    }
    for(let i=0;i<3;i++){
      let x=i*w/3;
      g.fillStyle='#2c1713'; g.globalAlpha=.63;g.fillRect(x,0,2,h);g.fillRect(0,0,w,2);
      g.globalAlpha=.7;
      for(let j=0;j<6;j++){g.fillRect(x+7,10+46*j,3,3);g.fillRect(x+162,10+46*j,3,3)}
    }
    g.globalAlpha=.24;
    for(let i=0;i<120;i++){
      g.fillStyle='#692710';g.fillRect(rand()*w,rand()*13,rand()*9,rand()*rand()*80*wear)
    }
  });
  return new T.MeshStandardMaterial({map,roughness:.67,metalness:.19,emissiveMap:map,emissive:0xffffff,emissiveIntensity:.6,side:T.DoubleSide});
}
function buildStation(){
  const base=new T.Group(),fixed=new T.Group(); base.add(fixed);
  const bone=finish('#e0c6a1'), red=finish('#bd4d2c'), dark=finish('#313641',.42), bronze=finish('#b58853');
  const teal=basic('#52dacc',3),black=basic('#181922'),white=basic('#ffedac',5), amber=basic('#ffc268',3.7);
  function part(o,g,m,x=0,y=0,z=0){
    const mesh=new T.Mesh(g,m);mesh.position.set(x,y,z);o.add(mesh);return mesh;
  }
  const box=(o,m,x,y,z,w,h,d)=>part(o,new T.BoxGeometry(w,h,d),m,x,y,z);
  function bar(o,m,a,b,r=1,top=r,n=10){
    let dir=b.clone().sub(a);
    const mesh=part(o,new T.CylinderGeometry(top,r,dir.length(),n),m);
    mesh.position.copy(a).lerp(b,.5);mesh.quaternion.setFromUnitVectors(V(0,1,0),dir.normalize());return mesh;
  }
  const hoop=(o,m,x,y,z,r,t)=>part(o,new T.TorusGeometry(r,t,8,64),m,x,y,z);
  const bulb=(o,m,x,y,z,r)=>part(o,new T.SphereGeometry(r,12,8),m,x,y,z);
  const group=(o,x,y,z)=>{const a=new T.Group();a.position.set(x,y,z);o.add(a);return a};
  // Porcelain parabolic reflector, individually ribbed petals, suspended feed horn.
  const dish=group(fixed,-24,67,-3);
  dish.rotation.set(-.4,-.51,-.19);
  const ring=(r,a)=>V(r*Math.cos(a),r*Math.sin(a),r*r*.0065);
  const bowl=new T.LatheGeometry(Array.from({length:15},(_,i)=>V(3*i+1,.0065*(3*i+1)**2)),64);
  bowl.rotateX(Math.PI/2); part(dish,bowl,bone);
  hoop(dish,red,0,0,12,43,1.55);hoop(dish,bronze,0,0,9.5,38,.38);hoop(dish,dark,0,0,0,7,.8);
  for(let i=0;i<16;i++){
    const a=tau*i/16;
    for(let j=0;j<5;j++)bar(dish,bronze,ring(j*8.4+1,a),ring((j+1)*8.4+1,a),.36);
    if(!(i%4))bar(dish,dark,ring(40,a),V(0,0,32),.65);
  }
  bar(dish,red,V(0,0,26),V(0,0,36),4,2.4);bulb(dish,amber,0,0,36,1.8);
  bar(fixed,dark,V(-19,21,-8),V(-22,65,-5),7,4);
  bar(fixed,bronze,V(10,23,-7),V(-21,47,-5),2);
  // Broadcast booth: ivory dented armour, rust-coloured belt, bronze mullions.
  // Recess the back wall so the illuminated studio really has an open front.
  box(fixed,dark,0,0,-19,85,47,14);
  for(const s of [-1,1])box(fixed,dark,40*s,7,-3,6,23,23);
  box(fixed,red,0,-14,0,91,20,49);box(fixed,bone,0,22,0,93,7,51);
  box(fixed,bone,0,-24,0,88,4,46);box(fixed,bronze,0,18,24,92,2,7);
  const animateBooth=buildBooth(base);
  for(const s of [-1,1]){
    box(fixed,bone,40*s,6,12,6,25,22);
    for(let i=0;i<5;i++)box(fixed,black,s*40,2+i*2,23.2,4,.9,1);
    box(fixed,dark,s*28,5,8,12,17,5);
    for(let i=0;i<4;i++)box(fixed,i===2?teal:amber,s*28,i*3+1,11,8-i,.6,.5);
    for(let i=0;i<8;i++)box(fixed,dark,s*(29+i*1.8),-14,25,.9,12,1);
    for(let i=0;i<3;i++)box(fixed,amber,s*(24+i*5),-12,-25,2,6,.75);
    for(let i=0;i<2;i++){
      let x=s*(35-9*i);
      bar(fixed,i?red:bone,V(x,-43,-11),V(x,15,-11),5);
      bulb(fixed,i?red:bone,x,-43,-11,5);
      for(const y of [-39,-30])bar(fixed,dark,V(x,y,-11),V(x,y+2,-11),5.25);
    }
  }
  for(const s of [-1,1])box(fixed,bronze,s*21.7,7,23,1.1,23,2);
  for(const y of [-4,16])box(fixed,white,0,y,21,75,.55,1);
  // A double-sided, hand-lettered enamel frequency plate.
  const plate=texture(1024,320,(g,w,h)=>{
    g.fillStyle='#581d13';g.fillRect(0,0,w,h);g.strokeStyle='#e0ac77';g.lineWidth=12;g.strokeRect(14,14,w-28,h-28);
    g.translate(505,253);g.rotate(-.025);g.fillStyle='#ffe8ab';g.textAlign='center';
    g.font='italic 900 290px Georgia,serif';g.fillText('99.3',0,-12,725);
    for(let s of [-1,1])for(let j=0;j<3;j++)g.fillRect(s*390-9,-110-j*31,22,15);
  });
  const sign=new T.MeshBasicMaterial({map:plate,color:new T.Color(2.4,2.4,2.4)});
  part(fixed,new T.PlaneGeometry(51,16),sign,0,-14,25.2);
  part(fixed,new T.PlaneGeometry(52,16),sign,0,6,-26.3).rotation.y=Math.PI;
  // Three separate solar wings, one hanging on a bent hinge.
  const solar=texture(768,384,(g,w,h)=>{
    const grad=g.createLinearGradient(0,0,w,h);grad.addColorStop(0,'#193048');grad.addColorStop(.46,'#3e648c');grad.addColorStop(1,'#1e223e');
    g.fillStyle=grad;g.fillRect(0,0,w,h);
    for(let i=0;i<w;i+=12){g.fillStyle=i%64===0?'#adbbcb':'#93bfe055';g.fillRect(i,0,i%64===0?4:2,h)}
    for(let i=0;i<h;i+=32){g.fillStyle=i%96===0?'#e3ba86':'#87abc9';g.fillRect(0,i,w,i%96===0?5:2)}
  });
  const cells=new T.MeshStandardMaterial({map:solar,emissiveMap:solar,emissive:0xffffff,emissiveIntensity:.9,side:T.DoubleSide,metalness:.38,roughness:.4});
  for(const s of [-1,1]){
    for(let y of [-4,6])bar(fixed,bone,V(40*s,y,-7),V(152*s,y,-7),1.4);
    for(let k=0;k<10;k++)bar(fixed,bronze,V((44+k*10)*s,k%2?6:-4,-7),V((54+k*10)*s,k%2?-4:6,-7),.72);
    bulb(fixed,s>0?teal:amber,153*s,1,-7,2);
  }
  for(const [x,y,rz,rx] of [[-106,2,.08,-.3],[106,24,.025,.18],[103,-32,-.22,-.52]]){
    bar(fixed,dark,V(x,1,-7),V(x,y,0),2.4);
    bar(fixed,bronze,V(x-10,1,-7),V(x,y,0),1.1);
    const p=group(fixed,x,y,0);p.rotation.set(rx,.07,rz);
    part(p,new T.PlaneGeometry(87,43),cells);
    for(const s of [-1,1]){
      box(p,bronze,s*44,0,0,1.4,45,2);box(p,bone,0,s*22,0,89,1.6,2);
      box(p,dark,s*15,0,0,1.3,45,2);
    }
  }
  // Salvaged mast, ladder bracing and the beacon.
  const tower=group(fixed,29,25,-8);
  for(let s of [-1,1]){
    bar(tower,bone,V(7*s,0,0),V(s,64,0),1.2,.7);
    bar(tower,dark,V(6*s,0,0),V(42*s,0,-7),1);
  }
  for(let i=0;i<9;i++)bar(tower,i%2?red:bone,V((i%2?-1:1)*(7-i*.64),i*7,0),V((i%2?1:-1)*(6.36-i*.64),i*7+7,0),.72);
  for(let i=0;i<3;i++)box(tower,dark,0,43+i*6,0,23-i*4,1.5,1.5);
  bar(tower,red,V(0,60,0),V(0,78,0),1.2,.7);
  for(let i=0;i<4;i++)bar(fixed,i%2?bronze:bone,V(i*6-7,-25,1),V(i*6-7,-44-7*i,1),1,.4);
  const lamp=basic('#ff4720',7);bulb(fixed,lamp,29,103,-8,3);
  // Bake the fixed rig into one draw per material. The dish and vanes are fully 3D.
  fixed.updateMatrixWorld(true);
  const batches=new Map();
  fixed.traverse(m=>{
    if(!m.isMesh)return;
    const geo=m.geometry.index?m.geometry.toNonIndexed():m.geometry;
    geo.applyMatrix4(m.matrixWorld);
    if(!batches.has(m.material))batches.set(m.material,[]);
    batches.get(m.material).push(geo);
    if(m.geometry!==geo)m.geometry.dispose();
  });
  base.remove(fixed);
  for(const [mat,geos] of batches){
    part(base,mergeGeometries(geos),mat);
    for(const g of geos)g.dispose();
  }
  const halo=texture(256,256,g=>{
    const a=g.createRadialGradient(128,128,0,128,128,127);
    for(const [p,c] of [[0,'#fffdea'],[.065,'#fff7bf'],[.14,'#ffac4fd9'],[.28,'#ff69298c'],[.52,'#ff452535'],[1,'#ff300000']])a.addColorStop(p,c);
    g.fillStyle=a;g.fillRect(0,0,256,256)
  });
  const sprite=new T.Sprite(new T.SpriteMaterial({map:halo,transparent:true,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false}));
  sprite.position.set(29,103,-4);base.add(sprite);
  return {base,update(t,d){
    animateBooth(t);
    const beat=Math.pow(.5+.5*Math.cos(t*4.4),6);
    lamp.color.set('#ff4214').multiplyScalar(2+beat*10);
    sprite.material.opacity=.52+.48*beat;
    sprite.scale.setScalar(Math.max(24,d*.042)*(1+.56*beat));
  }};
}

// Place once above the outbound track, leaving clear space for a straight fly-by.
// The initial heading matters only at the crossing. Turning afterwards never moves it.
export function createRelay(scene,centre,radius){
  const {base,update}=buildStation();
  base.visible=false;scene.add(base);
  let distance=Infinity,placed=false;
  const delta=V(),dir=V(),side=V(),top=V(),projected=V(),crossing=V(),forward=V();
  function place(state){
    if(placed)return;
    dir.set(0,0,1).applyQuaternion(state.q);
    side.set(-1,0,0).applyQuaternion(state.q);
    top.set(0,1,0).applyQuaternion(state.q);
    const r=crossing.copy(state.pos).sub(centre);
    const h=r.dot(dir);
    const travel=Math.sqrt(Math.max(0,h*h+(radius+35400)**2-r.lengthSq()))-h;
    base.position.copy(state.pos).addScaledVector(dir,travel).addScaledVector(side,175).addScaledVector(top,120);
    base.quaternion.copy(state.q).multiply(new T.Quaternion().setFromAxisAngle(V(0,1,0),Math.PI-1.00));
    base.rotateX(.4);
    base.rotateZ(-.09);
    placed=true;
  }
  const marker=document.getElementById('bearing'), tag=document.getElementById('range');
  return {
    place,
    reset(){base.visible=placed=false;distance=Infinity;marker.hidden=true},
    get position(){return base.position.clone()},
    offset(target){return target.copy(delta)},
    get distance(){return distance},
    get placed(){return placed},
    ahead(state){
      return placed && delta.dot(forward.set(0,0,1).applyQuaternion(state.q)) > .42*distance;
    },
    get reception(){return .11+.89/(1+Math.pow(Math.max(0,distance-525)/3250,1.5))},
    get range(){return distance<1000?Math.round(distance)+' m':(distance/1000).toFixed(1)+' km'},
    measure(state,t,alt){
      if(!placed)return;
      delta.subVectors(base.position,state.pos);
      distance=delta.length();
      base.visible=alt>10000&&distance<100000;
      if(base.visible)update(t,distance);
    },
    // Range affects guidance only. Never slow, steer, snap or retune the ship.
    guide(state,camera,alt,tuned){
      marker.hidden=true;
      if(!placed||!tuned||alt<13000||distance>50000)return '';
      forward.set(0,0,1).applyQuaternion(state.q);
      const along=delta.dot(forward),closing=state.vel.dot(delta)/Math.max(1,distance);
      camera.updateMatrixWorld();
      projected.copy(base.position).project(camera);
      const behind=projected.z>1||projected.z< -1;
      let x=projected.x*(behind?-1:1),y=-projected.y*(behind?-1:1);
      const edge=behind||Math.abs(x)>.82||Math.abs(y)>.69;
      if(edge){
        if(Math.abs(x)+Math.abs(y)<.001)x=1;
        const k=Math.max(Math.abs(x)/.83,Math.abs(y)/.67);x/=k;y/=k;
        marker.style.setProperty('--angle',Math.atan2(y*innerHeight,x*innerWidth)+'rad');
      }
      if(distance>1450||edge){
        marker.classList.toggle('edge',edge);
        marker.style.left=(50+x*50)+'%';marker.style.top=(50+y*50)+'%';
        tag.textContent=this.range;
        marker.hidden=false;
      }
      if(along<0&&closing<0&&distance<6500)return 'back';
      // Space braking is 420 m/s² with a two-second velocity lag. Allow a
      // response margin and leave the dish in view beside the flight line.
      const stop=state.speed**2/840 + 2*state.vel.length();
      return closing>38&&along>0&&along<stop+state.vel.length()*1.10+370
        &&along>distance*.65?'brake':'';
    }
  };
}
