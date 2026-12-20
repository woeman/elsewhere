// Browser draw rig for the authentic Elsewhere Commuter mesh. The body and each
// bare foot are separately driven, never joined by shin or leg geometry.
function drawCommuter(P,L,{frontFoot,rearFoot,tuck=0,pushTurn=0,pushLean=0,lean=0,roll=0,slopePitch=0,bail=false,frontFootYaw,rearFootYaw,camera}){
  // Regular stance: the authentic mesh's left side is toward the nose (+u).
  // Opening for the push rotates the chest from toe side (+w) toward travel.
  const turn=Math.min(1,pushTurn)*1.36;
  const project=(group,fn)=>{
    const {vertices,faces}=commuterMesh[group];
    const mapped=vertices.map(v=>fn(...v));
    for(const [color,a,b,c] of faces){
      const face=[mapped[a],mapped[b],mapped[c]];
      if(camera){
        const [a,b,c]=face,d=[b[0]-a[0],b[1]-a[1],b[2]-a[2]],e=[c[0]-a[0],c[1]-a[1],c[2]-a[2]];
        // Authoring coordinates swap original glTF depth/up; account for reflected winding.
        if((d[1]*e[2]-d[2]*e[1])*(camera[0]-a[0])+(d[2]*e[0]-d[0]*e[2])*(camera[1]-a[1])+(d[0]*e[1]-d[1]*e[0])*(camera[2]-a[2])>0)continue;
      }
      P(face,color,'',-.015);
    }
  };
  const body=(x,y,z)=>{
    const yaw=turn*(.56+.44*Math.min(1,Math.max(0,(y-.55)/.72))), tx=x*Math.cos(yaw)+z*Math.sin(yaw), tz=z*Math.cos(yaw)-x*Math.sin(yaw);
    const k=Math.max(0,y-.58);
    if(bail)return L((y-.66)*.9,.20+tx*.58,tz*.65+.14);
    const u=tx*.85+.15*pushLean+k*.13*pushLean,v=.18+y*.87-tuck*(.65+.40*k)-.09*pushLean;
    const tilt=slopePitch*.42;
    return L(u*Math.cos(tilt)-(v-.48)*Math.sin(tilt),.48+u*Math.sin(tilt)+(v-.48)*Math.cos(tilt),tz*.78+lean+.11*pushLean+k*roll*.14);
  };
  const origin=L(0,0,0), F=L(1,0,0).map((x,i)=>x-origin[i]), R=L(0,0,1).map((x,i)=>x-origin[i]);
  const foot=(pt,angle,pitch)=>(x,y,z)=>{
    const a=x*Math.cos(angle)+z*Math.sin(angle),b=z*Math.cos(angle)-x*Math.sin(angle);
    const u=a*Math.cos(pitch)-y*Math.sin(pitch),v=a*Math.sin(pitch)+y*Math.cos(pitch);
    return [pt[0]+(u*F[0]+b*R[0])*.70,pt[1]+v*.70-.035,pt[2]+(u*F[2]+b*R[2])*.70];
  };
  project('body',body);
  if(!bail){project('left',foot(frontFoot,frontFootYaw??0,slopePitch));project('right',foot(rearFoot,rearFootYaw??0,slopePitch*(1-pushTurn)));}
}

// A tiny depth buffer scoped to the model's screen bounds. This avoids wrong
// triangle ordering/self-occlusion without requiring GPU drivers or WebGL.
function drawCommuterDepth(ctx,project,enqueue,L,pose) {
  const tris=[], cache=new Map();
  let x0=Infinity,y0=Infinity,x1=-Infinity,y1=-Infinity,d=0,count=0;
  drawCommuter((points,color)=>{
    const t=points.map(p=>{
      if(!cache.has(p))cache.set(p,project(p));
      return cache.get(p);
    });
    if(t.some(p=>!p||p[2]<=.24))return;
    for(const [x,y,z] of t){
      x0=Math.min(x0,x);y0=Math.min(y0,y);x1=Math.max(x1,x);y1=Math.max(y1,y);d+=z;count++;
    }
    tris.push([t,color.map(c=>parseInt(c,16))]);
  },L,{...pose,camera:undefined});
  if(!count)return;
  x0=Math.max(0,Math.floor(x0));y0=Math.max(0,Math.floor(y0));
  x1=Math.min(ctx.canvas.width,Math.ceil(x1));y1=Math.min(ctx.canvas.height,Math.ceil(y1));
  const w=x1-x0,h=y1-y0;
  if(w<1||h<1)return;
  const ratio=Math.min(1,340/Math.max(w,h)), rw=Math.ceil(w*ratio),rh=Math.ceil(h*ratio);
  enqueue(d/count-.14,()=>{
    if(!drawCommuterDepth.canvas)drawCommuterDepth.canvas=document.createElement('canvas');
    const off=drawCommuterDepth.canvas;off.width=rw;off.height=rh;
    const oc=off.getContext('2d'), img=oc.createImageData(rw,rh), px=img.data;
    const zbuf=new Float32Array(rw*rh);
    for(const [tri,[ca,cb,cc]] of tris){
      const ar=ca>>16,ag=(ca>>8)&255,ab=ca&255, br=(cb>>16)-ar,bg=((cb>>8)&255)-ag,bb=(cb&255)-ab,cr=(cc>>16)-ar,cg=((cc>>8)&255)-ag,cblue=(cc&255)-ab;
      const [[ax,ay,az],[bx,by,bz],[cx,cy,cz]]=tri.map(([x,y,z])=>[(x-x0)*ratio,(y-y0)*ratio,1/z]);
      const ux=bx-ax,uy=by-ay,vx=cx-ax,vy=cy-ay, det=ux*vy-uy*vx;
      if(Math.abs(det)<.00001)continue;
      const xl=Math.max(0,Math.ceil(Math.min(ax,bx,cx)-.5)),xr=Math.min(rw-1,Math.floor(Math.max(ax,bx,cx)-.5));
      const yl=Math.max(0,Math.ceil(Math.min(ay,by,cy)-.5)),yr=Math.min(rh-1,Math.floor(Math.max(ay,by,cy)-.5));
      const ia=1/det,drx=vy*ia,dry=-uy*ia;
      for(let y=yl;y<=yr;y++){
        const oy=y+.5-ay,ox=xl+.5-ax;
        let a=(ox*vy-oy*vx)*ia,b=(ux*oy-uy*ox)*ia, i=y*rw+xl;
        for(let x=xl;x<=xr;x++,i++,a+=drx,b+=dry) {
          if(a<0||b<0||a+b>1)continue;
          const z=az+a*(bz-az)+b*(cz-az);
          if(z<=zbuf[i])continue;
          zbuf[i]=z;
          const j=i*4;px[j]=ar+a*br+b*cr;px[j+1]=ag+a*bg+b*cg;px[j+2]=ab+a*bb+b*cblue;px[j+3]=255;
        }
      }
    }
    // The exported mesh contains separately decimated cloth/portrait shells.
    // Repair isolated subpixel gaps, never close silhouettes or the foot gap.
    for(let y=1;y<rh-1;y++)for(let x=1;x<rw-1;x++){
      const i=y*rw+x,j=i*4;
      if(zbuf[i])continue;
      const q=[i-1,i+1,i-rw,i+rw];
      const sample=q.map(k=>zbuf[k]);
      if(sample.every(v=>v>0)&&Math.max(...sample)-Math.min(...sample)<.013){
        for(let c=0;c<3;c++)px[j+c]=(px[q[0]*4+c]+px[q[1]*4+c]+px[q[2]*4+c]+px[q[3]*4+c])/4;
        px[j+3]=255;
      }
    }
    oc.putImageData(img,0,0);ctx.drawImage(off,x0,y0,w,h);
  });
}
