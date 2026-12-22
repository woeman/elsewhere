/* The Orrery · Vesper Slingshot. Visual feedback for one Gyre route. */
(function () {
  'use strict';

  window.createVesperSlingshot = function (W, SK, scene, rider, planetArt, bestOpen) {
    const vesper = W.PLANETS.find(p => p.id === 'vesper');
    const prism = W.PLANETS.find(p => p.id === 'prism');
    const ramp = vesper?.feats.find(f => f.gyre && f.at[0] === 0 && f.at[1] === 270);
    if (!ramp || !prism) return null;

    const cue = createPulse(W, SK, vesper, prism, ramp, planetArt[vesper.idx].group, bestOpen);
    const light = createPrismLight(scene, rider, ramp, vesper, prism, planetArt[prism.idx].group);
    return {
      begin: light.begin,
      touchdown: light.touchdown,
      reset() {
        cue.reset();
        light.reset();
      },
      update(dt, skater, gyre, camera, orbitT, warp, input) {
        cue.update(skater, orbitT, warp, input, dt);
        light.update(dt, skater, gyre, camera);
      }
    };
  };

  // Only the prediction copy advances here. The live skater, camera and
  // orbital clock are read-only and the Gyre still chooses its own target.
  function createPulse(W, SK, P, B, ramp, group, bestOpen) {
    const V=THREE.Vector3;
    const lip=W.localToDir(ramp,P.radius,ramp.L,0);
    const lipOffset=lip.clone().multiplyScalar(W.heightAt(P,lip));
    const probe=SK.create(P);
    const control={steer:0,brake:0,push:0,crouch:0};
    const position=new V(),up=new V(),target=new V(),start=new V(),work=new V();
    function coordinates(d) {
      const a=Math.acos(Math.min(1,Math.max(-1,d.dot(ramp.c))));
      const scale=P.radius*(a<1e-7?1:a/Math.sin(a));
      return [d.dot(ramp.t1)*scale,d.dot(ramp.t2)*scale];
    }
    // A fresh gap check keeps the pulse from trailing a stale 4 Hz launch window.
    // At takeoff the highest open target wins, even when two planets are in range.
    function inSight(t,offset,normal) {
      W.orbitPos(P,t,start);
      position.copy(start).add(offset);
      let winner=null, high=-Infinity;
      for (const other of W.PLANETS) {
        if(other===P) continue;
        W.orbitPos(other,t,target);
        if(target.distanceTo(start)-P.radius-other.radius>=W.LAUNCH_WINDOW) continue;
        const height=target.sub(position).normalize().dot(normal);
        if(height>high){winner=other;high=height}
      }
      return winner===B && high>=0.22;
    }
    function ready(s,t,warp,input) {
      if(s.planet!==P || s.mode!=='ground')return false;
      const now=bestOpen(position.copy(P.center).add(lipOffset),lip);
      if(!now || now.B!==B || now.el<0.22 || !inSight(t,lipOffset,lip)) return false;
      // Close to the ramp, predict a straight run-out using the real fixed-step
      // ground integrator on an isolated copy. Never grant a launch or aim the board.
      up.copy(s.p).normalize();
      const [x,y]=coordinates(up);
      if(x < -36 || x>ramp.L || Math.abs(y)>12 || s.v.dot(ramp.t1)<0.3)return false;
      probe.planet=P;probe.mode='ground';probe.p.copy(s.p);probe.v.copy(s.v);
      probe.n.copy(s.n);probe.f.copy(s.f);probe.events.length=0;
      probe.info.gyre=s.info.gyre;
      probe.lean=s.lean;probe.crouch=s.crouch;probe.groundT=0;probe.fakie=s.fakie;
      probe.grindCooldown=0;probe.spinPending=0;probe.spinPendingT=0;
      control.push=input.push;control.brake=input.brake;control.crouch=input.crouch;
      for(let i=1;i<=480;i++){
        SK.step(probe,1/120,control);
        if(probe.mode==='ground')continue;
        const L=probe.launch;
        if(probe.mode!=='air'||!L||L.kind!=='ramp'||!L.gyre||L.rise<=2.5)return false;
        up.copy(probe.p).normalize();
        const [along,across]=coordinates(up);
        if(Math.abs(along-ramp.L)>0.6||Math.abs(across)>ramp.w)return false;
        const at=t+i/120*warp;
        return inSight(at,probe.p,up) && inSight(at+0.05*warp,probe.p,up);
      }
      return false;
    }
    // Copy only the few rendered terrain triangles on this ramp. Their interpolated
    // ramp coordinates follow the existing faceted mesh right up to the lip.
    const terrain=group.getObjectByName('terrain').geometry.attributes.position;
    const verts=[],coords=[];
    for(let i=0;i<terrain.count;i+=3){
      if(work.fromBufferAttribute(terrain,i).normalize().dot(ramp.c)<.968)continue;
      const xy=[0,1,2].map(j=>coordinates(work.fromBufferAttribute(terrain,i+j).normalize()));
      if(xy.every(p=>p[0]<0)||xy.every(p=>p[0]>ramp.L)||xy.every(p=>p[1]<-ramp.w)||xy.every(p=>p[1]>ramp.w))continue;
      for(let j=0;j<3;j++){
        work.fromBufferAttribute(terrain,i+j);
        verts.push(work.x,work.y,work.z);
        coords.push(xy[j][0]/ramp.L,xy[j][1]/ramp.w);
      }
    }
    const geom=new THREE.BufferGeometry();
    geom.setAttribute('position',new THREE.Float32BufferAttribute(verts,3));
    geom.setAttribute('uv',new THREE.Float32BufferAttribute(coords,2));
    const mat=new THREE.ShaderMaterial({
      uniforms:{phase:{value:0}},transparent:true,depthWrite:false,
      polygonOffset:true,polygonOffsetFactor:-2,polygonOffsetUnits:-3,
      vertexShader:`
        varying vec2 deck;
        void main(){deck=uv;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}
      `,
      fragmentShader:`
        uniform float phase;
        varying vec2 deck;
        void main(){
          float x=deck.x, y=abs(deck.y);
          if(x<0. || x>1. || y>1.) discard;
          float feather=smoothstep(0.,.052,x)*(1.-smoothstep(.93,1.,y));
          // A curved wave with a trailing echo, two bright tips and violet falloff.
          float u=x+.16*y*y;
          float delta=mod(phase*1.26-u+.27,1.26)-.27;
          float core=1.-smoothstep(.009,.029,abs(delta));
          float wave=exp(-abs(delta)*12.);
          float echo=.62*(1.-smoothstep(.005,.019,abs(delta-.115)));
          float wake=exp(-max(delta,0.)*5.5)*smoothstep(-.03,.02,delta);
          float edge=exp(-abs(y-.86)*44.);
          float shine=max(core,echo)+edge*(.28+.65*wave);
          vec3 rgb=mix(vec3(.64,.015,.58),vec3(1.,.015,.70),clamp(wave*2.+.25,0.,1.));
          rgb=mix(rgb,vec3(1.,.64,.96),clamp(shine*.92,0.,1.));
          float alpha=clamp(.1+.65*wave+.57*wake+shine+edge*.45,0.,1.)*feather;
          gl_FragColor=vec4(rgb,alpha);
        }
      `
    });
    const pulse=new THREE.Mesh(geom,mat);
    pulse.name='Vesper 270 / Prism pulse';pulse.visible=false;group.add(pulse);
    let clock=0;
    return {
      reset() { clock=0; pulse.visible=false; },
      update(s,t,warp,input,dt) {
        pulse.visible=ready(s,t,warp,input);
        clock=pulse.visible?(clock+dt)%0.83:0;
        mat.uniforms.phase.value=clock/.83;
      }
    };
  }

  // Vesper Slingshot. Read the live wheel transforms and skate events.
  // Both meshes belong exclusively to the 270° Vesper-to-Prism transfer.
  function createPrismLight(scene, rider, ramp, vesper, prism, prismGroup) {
    const V=THREE.Vector3, lip=new V(), pivot=rider.boardPivot;
    const geometry=new THREE.BufferGeometry(), count=100, life=.72;
    const positions=new THREE.BufferAttribute(new Float32Array(count*2*3),3).setUsage(THREE.DynamicDrawUsage);
    const coords=new THREE.BufferAttribute(new Float32Array(count*2*3),3).setUsage(THREE.DynamicDrawUsage);
    const faces=[];
    for(let i=0;i<count-1;i++){const j=i*2; faces.push(j,j+1,j+2,j+2,j+1,j+3)}
    geometry.setAttribute('position',positions);
    geometry.setAttribute('ribbon',coords);
    geometry.setIndex(faces);
    const trailShader = new THREE.ShaderMaterial({
      transparent:true,depthWrite:false,side:THREE.DoubleSide,
      uniforms:{fade:{value:1}},
      vertexShader:`
        attribute vec3 ribbon;
        varying vec3 r;
        void main(){
          r=ribbon;
          gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);
        }`,
      fragmentShader:`
        varying vec3 r;
        uniform float fade;
        void main(){
          float x=abs(r.x), age=r.y, ice=smoothstep(.27,.85,r.z);
          float hot=1.-smoothstep(.035,.16,x);
          float glow=exp(-x*4.7);
          float filament=1.-smoothstep(.008,.052,abs(x-.26-.05*sin(age*12.)));
          vec3 neon=mix(vec3(1.,.022,.54),vec3(.11,.85,1.),ice);
          neon+=vec3(.075,0.,.37)*sin(3.14159*ice);
          vec3 color=mix(neon,vec3(1.,.98,1.),hot*.83+.35*filament);
          float alpha=(hot*.65+glow*1.04+filament*.36)*(1.-smoothstep(.06,1.,age));
          gl_FragColor=vec4(color,clamp(alpha,0.,1.)*fade);
        }`
    });
    const trails=new THREE.Group();
    trails.name='Vesper 270 / wheel light';
    function strand(g){
      const mesh=new THREE.Mesh(g,trailShader);
      mesh.frustumCulled=false;mesh.renderOrder=8;
      trails.add(mesh);return mesh;
    }
    const streams=[strand(geometry),strand(geometry.clone())];
    scene.add(trails);

    // Re-use Prism's actual terrain vertices so the fronts wrap up both
    // walls and stay fixed to the orbiting planet even as the rider rolls on.
    const wave=new THREE.Mesh(prismGroup.getObjectByName('terrain').geometry,new THREE.ShaderMaterial({
      uniforms:{origin:{value:new V()},axis:{value:new V()},across:{value:new V()},age:{value:0}},
      transparent:true,depthWrite:false,polygonOffset:true,polygonOffsetFactor:-2,polygonOffsetUnits:-3,
      vertexShader:`
        varying vec3 rel;
        uniform vec3 origin;
        void main(){
          rel=position-origin;
          gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);
        }`,
      fragmentShader:`
        varying vec3 rel;
        uniform vec3 axis,across;
        uniform float age;
        void main(){
          float dist=length(rel);
          if(dist>10.5) discard;
          vec2 p=vec2(dot(rel,axis),dot(rel,across));
          float a=atan(p.y,p.x);
          float face=cos(mod(a+.261799,.523599)-.261799);
          float r=dist*face;
          float u=age;
          float front=r-(.24+9.35*(1.-pow(1.-u,1.55)));
          float peak=1.-smoothstep(.028,.125,abs(front));
          float echo=1.-smoothstep(.018,.091,abs(front+.35+u*1.55));
          float fleck=pow(max(0.,cos(12.*a)),10.);
          float fringe=exp(-abs(front)*3.6);
          float base=exp(-abs(front+.22)*1.7);
          float flash=exp(-dist*1.35)*exp(-u*11.);
          vec3 tint=mix(vec3(.20,.015,.53),vec3(.61,.06,.94),.5+.5*sin(6.*a));
          tint=mix(tint,vec3(.04,.86,1.),fringe);
          tint=mix(tint,vec3(.91,1.,1.),min(1.,peak*.91+fleck*fringe+flash));
          tint=mix(tint,vec3(1.,.18,.83),echo);
          float strength=base*.73+peak+echo*.85+fleck*fringe+flash;
          gl_FragColor=vec4(tint,min(strength,1.)*(1.-smoothstep(.32,1.,age)));
        }`
    }));
    wave.name='Prism / contact ripple';wave.renderOrder=7;prismGroup.add(wave);
    const u=wave.material.uniforms;
    let flying=false, clock=0, started=-1, impact=-1, wheels=[], samples=0, newest=0;
    const history=Array.from({length:count},()=>({c:new V(),d:new V(),time:0,color:0}));
    const at=i=>history[(newest-i+count)%count];
    const edge=new V(),point=new V(),direction=new V(),sight=new V(),normal=new V(),left=new V(),right=new V();
    function reset(){
      flying=trails.visible=wave.visible=false;
      impact=started=-1;clock=samples=newest=0;
      wheels=[];
    }
    function begin(g,launch){
      reset();
      if(g.A!==vesper||g.B!==prism||!launch||!launch.gyre||launch.kind!=='ramp')return;
      lip.copy(g.Srel).normalize();
      const a=Math.acos(THREE.MathUtils.clamp(lip.dot(ramp.c),-1,1));
      const scale=vesper.radius*(a<1e-7?1:a/Math.sin(a));
      if(Math.abs(lip.dot(ramp.t1)*scale-ramp.L)>.65||Math.abs(lip.dot(ramp.t2)*scale)>ramp.w)return;
      // Pick the two actual wheel meshes, underneath the animated board spin.
      pivot.traverse(m=>{
        if(m.isMesh && m.geometry.type==='CylinderGeometry' && m.position.z<0 && Math.abs(m.position.x)>.01)wheels.push(m);
      });
      flying=wheels.length===2;
    }
    function touchdown(planet,event){
      if(!flying||planet!==prism)return;
      flying=false;impact=clock;
      u.origin.value.copy(event.p);
      u.axis.value.set(0,1,0);
      if(Math.abs(event.n.y)>.95)u.axis.value.set(1,0,0);
      u.across.value.crossVectors(event.n,u.axis.value).normalize();
      u.axis.value.crossVectors(u.across.value,event.n);
      wave.visible=true;
    }
    function record(phase){
      if(started<0)started=clock;
      newest=(newest+1)%count;samples=Math.min(count,samples+1);
      wheels[0].getWorldPosition(left);wheels[1].getWorldPosition(right);
      const h=at(0);
      h.c.copy(left).lerp(right,.5);
      h.d.subVectors(right,left).multiplyScalar(.5);
      h.time=clock;h.color=phase;
    }
    function draw(mesh,sign,camera){
      const geom=mesh.geometry,attr=geom.attributes;
      let n=0;
      for(;n<samples;n++){
        const s=at(n),age=(clock-s.time)/life;
        if(age>=1)break;
        // Keep the heads precisely on the wheels. Allow the light to fan out
        // downstream along the recorded axle, including its rotation during a trick.
        point.copy(s.c).addScaledVector(s.d,sign*(1+7*Math.sin(age*2.42)));
        direction.subVectors(at(Math.max(0,n-1)).c,at(Math.min(samples-1,n+1)).c).normalize();
        sight.subVectors(camera.position,point);
        const span=sight.length();
        normal.crossVectors(direction,sight).normalize();
        if(n && normal.dot(edge)<0)normal.negate();
        edge.copy(normal);
        const width=(.20+Math.min(42,span)*.017)*(.73+.54*Math.sin(age*3.14))*(1-.68*age*age);
        normal.multiplyScalar(width);
        for(let k=0;k<2;k++){
          const j=2*n+k,b=2*k-1;
          attr.position.setXYZ(j,point.x+normal.x*b,point.y+normal.y*b,point.z+normal.z*b);
          attr.ribbon.setXYZ(j,b,age,s.color);
        }
      }
      geom.setDrawRange(0,6*Math.max(0,n-1));
      attr.position.needsUpdate=attr.ribbon.needsUpdate=true;
    }
    function update(dt,s,g,camera){
      if(!flying && impact<0)return;
      clock+=dt;
      if(flying){
        if(s.mode==='gyre' && g.t>0)record(Math.min(1,g.t/g.T));
        else if(s.mode==='air' && s.planet===prism)record(1);
        else if(s.mode!=='gyre'){reset();return}
      }
      if(impact>=0){
        u.age.value=(clock-impact)/.83;
        if(u.age.value>=1){reset();return}
      }
      const fade=impact<0?1:Math.max(0,1-(clock-impact)/.18);
      trails.visible=samples>1 && fade>0;
      if(trails.visible){
        trailShader.uniforms.fade.value=fade;
        draw(streams[0],-1,camera);draw(streams[1],1,camera);
      }
    }
    reset();
    return {begin,touchdown,update,reset};
  }
})();
