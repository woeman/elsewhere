(function (host) {
  'use strict';
  const DT=1/120, clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
  const wrap=(a)=>Math.atan2(Math.sin(a),Math.cos(a));
  const defaults=Object.freeze({pushImpulse:1.32,maxSpeed:8.4,rollLoss:.46,brake:7.8,turnRate:2.12,gravity:15.8,pop:4.62,popOut:3.38,catchWidth:.58,catchAngle:.49,grindLoss:.48,deadzone:.19,loadGate:.62,flickGate:.48,flickWindow:.24,wheelbase:.57,landAngle:.68});
  // Board yaw/roll in turns, relative to the approach. Positive yaw sends the
  // nose toward the rider's toe side in regular stance (backside shove).
  // Frontside shove sends the nose heel-side; mirror both axes for goofy.
  const tricks=Object.freeze({
    Ollie:[0,0,.22,50],Nollie:[0,0,.22,50],
    Kickflip:[0,1,.32,100],Heelflip:[0,-1,.32,100],
    'Tre flip':[1,1,.46,220],'Laser flip':[-1,-1,.49,240],Hardflip:[-.5,1,.40,160]
  });
  function boardRotation(name,air,stance=1){
    const [yaw,roll,duration]=tricks[name]||[0,0,1];
    const p=clamp(air/duration,0,1), q=p*p*(3-2*p);
    return {yaw:yaw*q*Math.PI*2*stance,roll:roll*q*Math.PI*2*stance,
      pitch:name==='Hardflip'?.95*Math.sin(Math.PI*p):0, done:p===1};
  }
  function finishable(s){return !s.flip||boardRotation(s.flip,s.air).done;}
  function newSession(park){
    const mark={...park.spawn};
    return {x:mark.x,y:0,z:mark.z,yaw:mark.yaw,v:0,vy:0,mode:'roll',side:0,mark,time:0,pushAt:0,air:0,quarterAir:null,flip:'',grind:0,grindId:0,noCatch:false,chain:[],line:'',best:0,score:0,bailAt:0,queue:null,fx:'',eventId:0,eventTime:0};
  }
  function gesture(){return {armed:0,lastY:0,transitionAt:-1,below:false,up:false,gesture:''};}
  function sampleStick(g,x,y,now,t=defaults){
    if(Math.hypot(x,y)<t.deadzone){x=0;y=0;}
    let take='';
    if(Math.abs(y)>=t.loadGate){
      const sign=Math.sign(y);
      // A held tail/nose stays armed. The window applies to the release-to-flick gap.
      if(!g.armed || Math.sign(g.lastY)===sign && Math.abs(g.lastY)>=t.loadGate){
        g.armed=sign;g.transitionAt=-1;
      }else if(g.armed===sign){g.transitionAt=-1;}
    }
    if(g.armed && Math.sign(y)===-g.armed && Math.abs(y)>=t.flickGate && (g.transitionAt<0 || now-g.transitionAt<=t.flickWindow)){
      take=g.armed===-1?'Nollie':x>.37?'Kickflip':x<-.37?'Heelflip':'Ollie';
      g.armed=0;g.transitionAt=-1;
    }else if(g.armed && (Math.sign(y)!==g.armed || Math.abs(y)<t.loadGate)){
      if(g.transitionAt<0) g.transitionAt=now;
      if(now-g.transitionAt>t.flickWindow){g.armed=0;g.transitionAt=-1;}
    }
    g.lastY=y;g.gesture=take;return take;
  }
  function event(s,text){s.fx=text;s.eventId++;s.eventTime=s.time;}
  function reset(s,park){const k={...s.mark}, best=s.best, id=s.eventId;
    Object.assign(s,newSession(park),{x:k.x,y:surface(park,k.x,k.z),z:k.z,yaw:k.yaw,mark:k,best,eventId:id});event(s,'Back at the marker');}
  const ledges=p=>[p.ledge,...(p.ledges||[])].filter(Boolean);
  const edgeOf=l=>l.x+(l.edge==='right'?.5:-.5)*l.width;
  const edge=p=>edgeOf(p.ledge);
  const within=(x,z,l)=>z>=l.start&&z<l.end&&Math.abs(x-l.x)<l.width*.5;
  const quarterLength=q=>q.radius*Math.sin(q.angle);
  function quarterProfile(q,d){
    const a=clamp(d,0,quarterLength(q)), root=Math.sqrt(q.radius*q.radius-a*a);
    return {h:q.radius-root,slope:a/root};
  }
  function quarterAt(p,x,z){
    for(const q of p.quarters||[]){
      const d=(z-q.toe)*q.dir;
      if(Math.abs(x-q.x)<=q.width*.5&&d>=0&&d<=quarterLength(q)+1e-8)
        return {q,d,...quarterProfile(q,d)};
    }
    return null;
  }
  function terrain(p,x,z){
    const r=p.ramp,st=p.stairs;
    let h=quarterAt(p,x,z)?.h||0;
    if(r && Math.abs(x-r.x)<r.width*.5){
      if(z>=r.start && z<r.end) h=(z-r.start)/(r.end-r.start)*r.height;
      else if(r.runout&&z>=r.end&&z<r.runout) h=(r.runout-z)/(r.runout-r.end)*r.height;
    }
    if(st&&Math.abs(x-st.x)<st.width*.5){
      if(z>=st.approach&&z<st.start) h=Math.max(h,(z-st.approach)/(st.start-st.approach)*st.height);
      else if(z>=st.start&&z<st.lip) h=Math.max(h,st.height);
      else if(z>=st.lip&&z<st.end){
        h=Math.max(h,(st.steps-1-Math.floor((z-st.lip)/(st.end-st.lip)*st.steps))*st.height/st.steps);
      }
    }
    return h;
  }
  function surface(p,x,z){
    return ledges(p).reduce((h,l)=>within(x,z,l)?Math.max(h,l.height):h,terrain(p,x,z));
  }
  function tracks(p){
    return [...ledges(p).map(l=>({...l,trackX:edgeOf(l)})),...(p.rails||[]).map(l=>({...l,trackX:l.x,rail:true}))];
  }
  const railPosts=l=>[l.start+.22,(l.start+l.end)*.5,l.end-.22];
  function hitsRail(p,x,y,z){
    return (p.rails||[]).some(l=>Math.abs(x-l.x)<.13&&
      ((y<l.height&&railPosts(l).some(v=>Math.abs(z-v)<.11))||
        (z>=l.start&&z<=l.end&&y>l.height-.075&&y<l.height-.015)));
  }
  function bail(s){s.quarterAir=null;s.mode='bail';s.bailAt=s.time;s.chain=[];s.grind=0;s.queue=null;s.v*=.3;s.line='';event(s,'Bailed');}
  function takeoff(s,trick,t){
    const exit=s.mode==='grind';
    if(exit){s.noCatch=true;s.chain.push(s.grind>.15?'50–50 grind':'Tap'); s.grind=0;}
    if(!exit)s.chain=[];
    s.mode='air';s.air=0;s.vy=exit?t.popOut:t.pop;s.flip=trick;
    s.queue=null;s.chain.push(trick);event(s,trick);
  }
  function bank(s){
    if(!s.chain.length)return;
    const label=s.chain.join('  ›  ');
    s.score=s.chain.reduce((n,v)=>n+(v.includes('grind')?180:(tricks[v]?.[3]??50)),0);
    s.best=Math.max(s.best,s.score);s.chain=[];s.line=label;event(s,'Clean landing');
  }
  function tick(s,cmd,park,t=defaults,dt=DT){
    s.time+=dt;const paths=tracks(park);
    if(cmd.reset){reset(s,park);return s;}
    if(cmd.marker && s.mode==='roll'){
      s.mark={x:s.x,z:s.z,yaw:s.yaw};event(s,'Session marker set');
    }
    if(cmd.pop)s.queue={name:cmd.pop,until:s.time+.115};
    if(s.queue && s.queue.until<s.time) s.queue=null;
    if(s.mode==='bail'){
      s.x+=Math.sin(s.yaw)*s.v*dt;s.z+=Math.cos(s.yaw)*s.v*dt;
      s.v=Math.max(0,s.v-3.5*dt);
      if(s.time-s.bailAt>1.08){reset(s,park);}
      return s;
    }
    if(s.quarterAir){
      const a=s.quarterAir,q=a.q;
      s.air+=dt;
      const u=clamp(s.air/a.duration,0,1), v=1-u;
      // A guided aerial kickturn: retain launch tangent, turn at apex,
      // and enter the same surface pointing back down the transition.
      s.z=q.toe+q.dir*(quarterLength(q)+a.out*Math.sin(2*Math.PI*u)/(2*Math.PI));
      s.x=clamp(a.x+a.drift*u,q.x-q.width*.5+.24,q.x+q.width*.5-.24);
      s.y=a.h+a.vy*a.duration*u*v;s.vy=a.vy*(1-2*u);
      s.yaw=wrap(a.yaw+(q.dir===1?1:-1)*Math.PI*(u*u*(3-2*u)));
      if(u>=1){
        s.quarterAir=null;s.mode='roll';s.z=q.toe+q.dir*(quarterLength(q)-.003);
        s.y=terrain(park,s.x,s.z);s.vy=0;s.v=a.speed*.96;
        s.yaw=q.dir===1?Math.PI:0;s.flip='';s.noCatch=false;bank(s);
        if(!s.chain.length&&!a.trick)event(s,'Re-entry');
      }
      return s;
    }
    if(s.mode==='grind'){
      const l=paths[s.grindId];
      if(s.queue)takeoff(s,s.queue.name,t);
      else{
        s.grind+=dt; s.v=Math.max(1.3,s.v-t.grindLoss*dt);s.z+=Math.sign(Math.cos(s.yaw))*s.v*dt;
        if(s.z>l.end+.03||s.z<l.start-.03){
          if(s.grind>.15)s.chain.push('50–50 grind');
          s.mode='air';s.air=0;s.vy=0;s.flip='';s.grind=0;
        }
        return s;
      }
    }
    const grounded=s.mode==='roll';
    const approach=grounded?quarterAt(park,s.x,s.z):null;
    if(grounded && (!approach||approach.slope<.25) && cmd.push && s.time>=s.pushAt){
      s.v=Math.min(t.maxSpeed,s.v+t.pushImpulse*(1-s.v/(t.maxSpeed*1.5)));s.pushAt=s.time+.47;event(s,'Push');
    }
    const steer=clamp(cmd.steer||0,-1,1), roll=grounded?(cmd.brake?t.brake:t.rollLoss):.05;
    s.v=Math.max(0,s.v-roll*dt);
    s.yaw=wrap(s.yaw+(grounded?t.turnRate:.78)*steer*dt*(s.v<.15?.43:1.0));
    let longitudinal=Math.cos(s.yaw)*s.v, lateral=Math.sin(s.yaw)*s.v;
    if(approach){
      const {q,slope}=approach, norm=Math.hypot(1,slope);
      const axis=longitudinal-q.dir*t.gravity*.72*slope/norm*dt;
      // Let gravity reverse a coast naturally; orient downhill instead of
      // truncating at zero and leaving the skater hanging mid-transition.
      if(axis*q.dir<0&&longitudinal*q.dir>=0&&slope>.04){
        s.yaw=q.dir===1?Math.PI:0; lateral=0;
      }
      longitudinal=axis/norm;
      s.v=Math.min(t.maxSpeed,Math.hypot(axis,lateral));
    }
    if(grounded&&s.queue&&(!approach||approach.slope<1.7))takeoff(s,s.queue.name,t);
    const oldY=s.y,px=s.x,pz=s.z;
    s.x+=lateral*dt;s.z+=longitudinal*dt;
    if(approach&&s.mode==='roll'){
      const {q}=approach,len=quarterLength(q);
      if((s.z-q.toe)*q.dir>len && Math.abs(s.x-q.x)<q.width*.5&&longitudinal*q.dir>0){
        const {h,slope}=quarterProfile(q,len), tangential=longitudinal*q.dir*slope;
        const name=s.queue?.name||'';
        s.x=clamp(s.x,q.x-q.width*.5+.24,q.x+q.width*.5-.24);
        s.y=h;s.z=q.toe+q.dir*len;
        // At crawling speed tuck straight back into the transition.
        if(tangential<1.45&&!name){
          s.z-=q.dir*.003;s.y=terrain(park,s.x,s.z);s.yaw=q.dir===1?Math.PI:0;s.v=.9;
          return s;
        }
        const vy=Math.max(name?3.9:2.35,tangential+(name?1.1:.52)), duration=2*vy/(t.gravity*.90);
        s.mode='air';s.air=0;s.vy=vy;s.flip=name;s.queue=null;s.chain=name?[name]:[];
        s.quarterAir={q,h,duration,vy,x:s.x,yaw:q.dir===1?0:Math.PI,speed:s.v,
          out:longitudinal*q.dir*duration,drift:lateral*duration*.52,trick:name};
        event(s,name||'Lip air');return s;
      }
    }
    if(s.mode==='air'){
      s.air+=dt;s.y+=s.vy*dt;s.vy-=t.gravity*dt;
      const forward=Math.abs(wrap(s.yaw))<Math.PI*.5?0:Math.PI;
      const heading=Math.abs(wrap(s.yaw-forward));
      const eligible=!s.noCatch&&s.vy<0&&s.v>1.08&&heading<t.catchAngle&&finishable(s);
      if(eligible){
        const i=paths.findIndex(l=>oldY>=l.height&&s.y<=l.height&&s.z>=l.start&&s.z<=l.end&&Math.abs(s.x-l.trackX)<(l.rail?Math.min(.25,t.catchWidth):t.catchWidth));
        if(i>=0){
          const l=paths[i];s.grindId=i;s.mode='grind';s.x=l.trackX;s.y=l.height;s.yaw=forward;s.vy=0;s.flip='';s.grind=0;event(s,'50–50 grind');return s;
        }
      }
      const onLedge=ledges(park).find(l=>within(s.x,s.z,l));
      const h=surface(park,s.x,s.z);
      if(s.y<=h && (s.vy<0||oldY>surface(park,px,pz)-.04&&quarterAt(park,s.x,s.z))){
        if(oldY<h-.09&&!quarterAt(park,s.x,s.z)){s.x=px;s.z=pz;s.y=surface(park,px,pz);bail(s);return s;}
        s.y=h;s.vy=0;
        if(!finishable(s)||(onLedge && heading>t.landAngle))bail(s);
        else{s.mode='roll';s.flip='';s.noCatch=false;bank(s);}
      }
    }else{
      const h=surface(park,s.x,s.z);
      const support=surface(park,px,pz);
      if(h>support+.075&&!quarterAt(park,s.x,s.z)){s.x=px;s.z=pz;bail(s);return s;}
      if(support-h>.07){
        s.y=support;s.mode='air';s.vy=0;s.air=0;s.flip='';s.noCatch=true;
        // Drop from the bank or upper stair lip rather than snapping downward.
      } else s.y=h;
    }
    if(hitsRail(park,s.x,s.y,s.z)){
      s.x=px;s.z=pz;bail(s);return s;
    }
    const b=park.bounds;
    if(s.x<b.minX||s.x>b.maxX||s.z<b.minZ||s.z>b.maxZ){
      s.x=clamp(s.x,b.minX,b.maxX);s.z=clamp(s.z,b.minZ,b.maxZ);bail(s);
    }
    return s;
  }
  const api={DT,defaults,newSession,gesture,sampleStick,tick,edge,terrain,surface,railPosts,quarterAt,quarterProfile,quarterLength,clamp,wrap,tricks,boardRotation,finishable};
  if(typeof module==='object'&&module.exports)module.exports=api;else host.SkateCore=api;
})(typeof window==='undefined'?globalThis:window);
