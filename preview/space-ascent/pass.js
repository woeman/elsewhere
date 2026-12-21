// Camera-only assist. A slow, tuned approach opts in. Never writes the flight state.
import * as THREE from 'three';
const smooth=THREE.MathUtils.smoothstep;
const clamp=THREE.MathUtils.clamp;
export function makePassView(){
  const local=new THREE.Vector3(), inverse=new THREE.Quaternion();
  let active=false,overridden=false,retiring=false;
  const view={
    yaw:0,pitch:0,weight:0,side:1,
    reset(){active=overridden=retiring=false;this.weight=this.yaw=this.pitch=0;this.side=1},
    update(dt,state,relay,tuned,ctl){
      const {manual,reverse,cockpit,turning,camIdle}=ctl;
      let handYaw=0, handPitch=0;
      if(state.state!=='flying'||!relay.placed){this.reset();return {handYaw,handPitch}}
      const d=relay.distance;
      const closing=state.vel.dot(relay.offset(local))>0;
      local.applyQuaternion(inverse.copy(state.q).invert());
      const along=local.z;
      const approach=along>.55*d && closing;
      if(d>2200 && this.weight<.002) this.reset();
      if(cockpit){this.reset();overridden=d<1850;return {handYaw,handPitch}}
      if(!active && !overridden && !retiring && tuned && approach && d<1740 && state.vel.length()<250
          && camIdle>1.8 && !manual && !turning && !reverse){
        active=true;this.side=local.x<0?1:-1;
      }
      if(active && (manual||reverse||turning||!tuned||along < -180||d>1820||state.vel.length()>310)){
        active=false;retiring=true;
      }
      // Hand the exact view angles to the player's controls on the first input sample.
      if(manual && (this.weight>.0001||Math.abs(this.yaw)>.001||Math.abs(this.pitch)>.001)){
        handYaw=this.yaw;handPitch=this.pitch;
        this.yaw=this.pitch=0;overridden=true;
      }
      const w=active ? 1-smooth(d,420,1740) : 0;
      const eased=(curr,dest,response,limit)=>curr+clamp((dest-curr)*(1-Math.exp(-response*dt)),-dt*limit,dt*limit);
      const heading=clamp(Math.atan2(local.x,local.z),-2.35,2.35);
      this.weight=eased(this.weight,w,manual||reverse?3.8:1.8,1.1);
      this.yaw=eased(this.yaw,w*(heading+this.side*.079),active?5.8:1.05,active ? .74 : .86);
      this.pitch=eased(this.pitch,w*(Math.asin(clamp(local.y/Math.max(d,1e-6),-1,1))-.208),active?5.8:1.5,.54);
      if(!active && this.weight<.00001 && Math.abs(this.yaw)<.0001 && Math.abs(this.pitch)<.0001){
        this.yaw=this.pitch=this.weight=0;
        if(d>1800)retiring=overridden=false;
      }
      return {handYaw,handPitch};
    },
    get watching(){return active||this.weight>.1},
  };
  return view;
}
