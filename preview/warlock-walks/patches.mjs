// What build.mjs changes in each original. [exact text, replacement] pairs.
export default {

  'sepia-gloaming-v2': {
    patches: [
      // the lens bends the picture; look a touch inside its edges, so they never smear
      ['            vec2 baseUv = vUv;', '            vec2 baseUv = 0.5 + centered * ${window.Walk ? "0.975" : "1.0"};'],
      // bark painted in soft daubs rather than square ones
      ['ctx.fillRect(x, y, 4 + Math.random() * 14, 1.5 + Math.random() * 3.5);', '(window.Walk ? Walk.daub : ctx.fillRect).call(ctx, x, y, 4 + Math.random() * 14, 1.5 + Math.random() * 3.5);'],
      ['ctx.fillRect(x, y, 5 + Math.random() * 20, 3 + Math.random() * 12);', '(window.Walk ? Walk.daub : ctx.fillRect).call(ctx, x, y, 5 + Math.random() * 20, 3 + Math.random() * 12);'],
      ['            ctx.fillRect(x, y, 3 + Math.random() * 10, 4 + Math.random() * 14);\n', '            (window.Walk ? Walk.daub : ctx.fillRect).call(ctx, x, y, 3 + Math.random() * 10, 4 + Math.random() * 14);\n'],
      ['const targetSpeed = (isSprinting ? 39.0 : 23.0) * (1.0 + appState.gateSurge * 0.36);',
        'const targetSpeed = window.Walk && Walk.watching ? Walk.speed : (isSprinting ? 39.0 : 23.0) * (window.Walk ? 0.24 : 1.0 + appState.gateSurge * 0.36);'],
      ['      function animate() {\n        requestAnimationFrame(animate);\n', `      if (window.Walk) {
        const near = (list, x, z, r, f) => { for (let i = 0; i < list.length; i++) if (f(list[i], x, z, r)) return true; return false; };
        Walk.realm({
          id: 'warlock-sepia-gloaming', scene, camera, renderer, size: 2.3, keep: '#canvas-wrap', sky: [skyMesh],
          player, appState, applyTheme, postUniforms, archwayGates, solidPodiums3D, solidBoxes3D, solidCylinders3D, seraphState, syzygySeals, sever: (i) => severSeal(syzygySeals[i], clock.elapsedTime), sound, scatter: perchedRavens,
          feet: (v) => v.set(player.x, player.y, player.z),
          place: (p) => { player.x = p.x; player.z = p.z; player.y = p.y; player.vx = player.vy = player.vz = 0; player.onGround = true; player.pitch = 0; },
          setDir: (d) => { player.yaw = Math.atan2(-d.x, -d.z); },
          getDir: (v) => v.set(-Math.sin(player.yaw), 0, -Math.cos(player.yaw)),
          ground: (x, z, y) => getFloorHeightAt(x, z, y === undefined ? getTerrainHeight(x, z) : y),
          terrain: getTerrainHeight,
          air: () => !player.onGround && (Math.abs(player.vy) > 6 || player.jumpChain > 0),
          jump: () => triggerBigJump(), rising: () => player.onGround ? 0 : player.vy,
          fall: (climb) => { const a = 28.5, v = player.vy, s = v * v - 2 * a * climb; return { t: s > 0 ? (v + Math.sqrt(s)) / a : 0.6, reach: v > 0 ? v * v / (2 * a) - 1 : -0.5 }; }, dive: () => triggerCounterJump(), toll: () => triggerBellWave(),
          blocked: (x, y, z, r) =>
            near(solidCylinders3D, x, z, r, (c, x, z, r) => y > c.minY - r && y < c.maxY + r && (x - c.x) ** 2 + (z - c.z) ** 2 < (c.r + r) ** 2) ||
            near(solidBoxes3D, x, z, r, (b, x, z, r) => { if (y < b.minY - r || y > b.maxY + r) return false; const dx = x - b.cx, dz = z - b.cz; if (dx * dx + dz * dz > (b.boundR + r) ** 2) return false; return Math.abs(dx * b.cosY - dz * b.sinY) < b.halfW + r && Math.abs(dx * b.sinY + dz * b.cosY) < b.halfD + r; }) ||
            near(solidPodiums3D, x, z, r, (p, x, z, r) => y > p.bottomY - r && y < p.topY + r * 0.5 && (x - p.x) ** 2 + (z - p.z) ** 2 < (p.topRad * (0.24 + 0.75 * Math.pow(Math.max(0, Math.min(1, (y - p.bottomY) / Math.max(0.25, p.topY - p.bottomY))), 0.72)) + r) ** 2),
          look: { lift: 0.12, rim: 0.7, rimColour: 0xffb8f4, env: 0.7 }
        });
        if (Walk.watching) { appState.lowPolyDither = 0; postUniforms.uLowPoly.value = 0; }
      }

      function animate() {
        requestAnimationFrame(animate);
`],
      ['        renderer.setRenderTarget(renderTarget);\n        renderer.render(scene, camera);',
        '        const eye = window.Walk ? Walk.draw(dt) : camera;\n        renderer.setRenderTarget(renderTarget);\n        renderer.render(scene, eye);'],
    ],
  },

  'blackreach-sunken-mycelium': {
    patches: [
      // the lens bends the picture; look a touch inside its edges, so they never smear
      ['            vec2 uvW = clamp(vUv + warp, 0.003, 0.997);', '            vec2 uvW = clamp(0.5 + centered * ${window.Walk ? "0.972" : "1.0"} + warp, 0.003, 0.997);'],
      ['          const maxSpd = isBoosting ? 68.0 : 52.0;', '          const maxSpd = window.Walk && Walk.watching ? Walk.R.glideTop : isBoosting ? 68.0 : 52.0;'],
      ['            const speed = player.moveSpeed * sprintMult;',
        '            const speed = window.Walk && Walk.watching ? Walk.speed : player.moveSpeed * sprintMult * (window.Walk ? 0.2 : 1);'],
      ['      function animate() {\n        requestAnimationFrame(animate);\n', `      if (window.Walk) {
        const hit = (c, x, y, z, r) => {
          if (y < c.yMin - r || y > c.yMax + r) return false;
          const dx = x - c.x, dz = z - c.z;
          if (c.type === 'cyl') return dx * dx + dz * dz < (c.r + r) * (c.r + r);
          return Math.abs(dx * c.cosY - dz * c.sinY) < c.hx + r && Math.abs(dx * c.sinY + dz * c.cosY) < c.hz + r;
        };
        Walk.realm({
          id: 'warlock-blackreach', scene, camera, renderer, size: 2.35, near: 0.25, keep: '#canvas-container',
          player, game, LANDMARKS, glideTop: 6, glide: () => game.mode === 'skate', walkablePlatforms, solidColliders, mushroomRecords, postUniforms, resonanceGates, ROAD_PATHS, WATER_LEVEL, waterUniforms,
          veil: (i) => { while (currentVeilIdx !== i) cycleVeil(); }, carbon: (on) => { if (carbonModeActive !== on) toggleCarbonMode(); }, ring: () => triggerResonanceShockwave(),
          feet: (v) => v.set(player.x, player.y, player.z),
          place: (p) => { player.x = p.x; player.z = p.z; player.y = p.y; player.vy = 0; player.onGround = player.wasOnGround = true; player.pitch = 0; player.camDip = player.camDipVel = 0; game.mode = 'explore'; game.skateVx = game.skateVz = game.airCarryVx = game.airCarryVz = 0; },
          setDir: (d) => { player.yaw = Math.atan2(-d.x, -d.z); },
          getDir: (v) => v.set(-Math.sin(player.yaw), 0, -Math.cos(player.yaw)),
          ground: (x, z, y) => Math.max(getWalkableSurfaceAt(x, z, y === undefined ? 400 : y).y, WATER_LEVEL + 0.05),
          terrain: getTerrainHeight,
          air: () => !player.onGround && Math.abs(player.vy) > 5,
          jump: () => triggerJump(), rising: () => player.onGround ? 0 : player.vy,
          fall: (climb) => { const a = GRAVITY, v = player.vy, s = v * v - 2 * a * climb; return { t: s > 0 ? (v + Math.sqrt(s)) / a : 0.6, reach: v > 0 ? v * v / (2 * a) - 1 : -0.5 }; },
          blocked: (x, y, z, r) => { for (let i = 0; i < solidColliders.length; i++) if (hit(solidColliders[i], x, y, z, r)) return true; return false; },
          before: (cam) => { waterUniforms.uCameraPos.value.copy(cam.position); },
          look: { lift: 0.16, rim: 0.9, rimColour: 0x6ffcff, env: 0.75 }
        });
        if (Walk.watching) userHasInteracted = true;
      }

      function animate() {
        requestAnimationFrame(animate);
`],
      ['        if (waterMeshRef && camera.position.y > WATER_LEVEL - 0.5) {', '        const eye = window.Walk ? Walk.draw(dt) : camera;\n        if (waterMeshRef && eye.position.y > WATER_LEVEL - 0.5) {'],
      ['          reflCamera.aspect = camera.aspect;\n          reflCamera.fov = camera.fov;', '          reflCamera.aspect = eye.aspect;\n          reflCamera.fov = eye.fov;'],
      ['            camera.position.x,\n            2.0 * WATER_LEVEL - camera.position.y,\n            camera.position.z\n', '            eye.position.x,\n            2.0 * WATER_LEVEL - eye.position.y,\n            eye.position.z\n'],
      ['          reflCamera.rotation.y = camera.rotation.y;\n          reflCamera.rotation.x = -camera.rotation.x;\n          reflCamera.rotation.z = -camera.rotation.z;', '          reflCamera.rotation.y = eye.rotation.y;\n          reflCamera.rotation.x = -eye.rotation.x;\n          reflCamera.rotation.z = -eye.rotation.z;'],
      ['        renderer.setRenderTarget(renderTarget);\n        renderer.render(scene, camera);', '        renderer.setRenderTarget(renderTarget);\n        renderer.render(scene, eye);'],
    ],
  },

  'stillness-of-the-void-orbital': {
    patches: [
      // its gates pull anyone nearby off the path and up into the air; not while he is out for a walk
      ['        const targetGate = activePlanet.gates[activePlanet.targetGateIdx];\n        if (targetGate) {', '        const targetGate = activePlanet.gates[activePlanet.targetGateIdx];\n        if (targetGate && !(window.Walk && Walk.watching)) {'],
      ['            const linearSpeed = sprint ? 38.0 : 24.5;', '            const linearSpeed = window.Walk && Walk.watching ? Walk.speed : (sprint ? 38.0 : 24.5) * (window.Walk ? 0.25 : 1);'],
      ['      let ditherIndex = 0;\n', '      let ditherIndex = window.Walk ? 2 : 0;\n'],
      ['        if (!orbitsFrozen) simOrbitTime += dt;', '        if (!orbitsFrozen) simOrbitTime += dt * (window.Walk && Walk.watching ? Walk.R.drift : 1);'],
      ['        uDitherAmt: { value: DITHER_MODES[0].ditherAmt },\n        uColorSteps: { value: DITHER_MODES[0].colorSteps }', '        uDitherAmt: { value: DITHER_MODES[ditherIndex].ditherAmt },\n        uColorSteps: { value: DITHER_MODES[ditherIndex].colorSteps }'],
      ['      let prevTime = performance.now();\n\n      function animate(now) {', `      if (window.Walk) {
        const dirTmp = new THREE.Vector3(), rel = new THREE.Vector3();
        const surf = (n) => getPlanetSurfaceRadius(activePlanet, n.x, n.y, n.z);
        Walk.realm({
          id: 'warlock-stillness', scene, camera, renderer, size: 1.95, near: 0.12, keep: '#scene-container', round: true, sky: [skyDomeMesh],
          planets, postUniforms, skyUniforms, drift: 0.12, get planet() { return activePlanet; }, voidMoths,
          land: (i) => { activePlanet = planets[i]; surgeTimer = 0; surgeBridgeActive = surgePulseActive = false; applyPlanetArtAtmosphere(activePlanet); skyUniforms.uArtMode.value = targetArtMode; },
          clock: (t) => { simOrbitTime = t; planets.forEach((p, i) => { evalPlanetOrbit(i, t, p.center); p.prevCenter.copy(p.center); if (p.group) p.group.position.copy(p.center); }); }, freeze: (on) => { orbitsFrozen = on; },
          origin: (v) => v.copy(activePlanet.center),
          surge: () => triggerAstralPlanetSurge(), jump: () => triggerBigJump(),
          feet: (v) => v.copy(activePlanet.center).addScaledVector(playerNormal, playerRadius),
          up: (p, out) => out.copy(p).sub(activePlanet.center).normalize(),
          point: (a) => { dirTmp.set(a[0], a[1], a[2]).normalize(); return new THREE.Vector3().copy(activePlanet.center).addScaledVector(dirTmp, surf(dirTmp)); },
          spot: (a) => { dirTmp.set(a[0], a[1], a[2]).normalize(); return new THREE.Vector3().copy(activePlanet.center).addScaledVector(dirTmp, surf(dirTmp) + (a[3] || 0)); },
          above: (p) => { rel.copy(p).sub(activePlanet.center); const l = rel.length(); rel.divideScalar(l); return l - surf(rel); },
          settle: (p, h) => { rel.copy(p).sub(activePlanet.center).normalize(); p.copy(activePlanet.center).addScaledVector(rel, surf(rel) + h); },
          place: (p) => { playerNormal.copy(p).sub(activePlanet.center).normalize(); playerRadius = surf(playerNormal); radialVelocity = 0; isGrounded = true; jumpCount = 0; playerWorldPos.copy(activePlanet.center).addScaledVector(playerNormal, playerRadius); smoothQuatInitialized = false; trailInitialized = false; },
          setDir: (d) => { playerForward.copy(d).addScaledVector(playerNormal, -d.dot(playerNormal)).normalize(); playerRight.crossVectors(playerForward, playerNormal).normalize(); },
          getDir: (v) => v.copy(playerForward),
          air: () => !isGrounded && playerRadius - surf(playerNormal) > 0.4,
          blocked: (x, y, z, r) => {
            const pl = activePlanet; if (!pl.solids) { pl.solids = []; pl.group.children.forEach((o, i) => { const l = o.position.length(); if (i > 1 && !(o.geometry && /Torus/.test(o.geometry.type)) && l > pl.radius - 2 && l < pl.radius + 4 && !pl.gates.some((g) => g.group === o || (g.mesh && g.mesh === o))) pl.solids.push([o.position.clone().normalize(), 0.7]); }); if (pl.idx === 0) pl.solids.push([startNormal.clone().set(0.24, 0.9, 0.36).normalize(), 2.6]); }
            rel.set(x, y, z).sub(pl.center); const l = rel.length(); if (l > pl.radius + 7) return false; rel.divideScalar(l);
            for (let i = 0; i < pl.solids.length; i++) { const s = pl.solids[i]; if (rel.dot(s[0]) > 0 && rel.distanceTo(s[0]) * pl.radius < s[1] + r) return true; }
            return false;
          },
          before: (cam) => {
            blackSunGroup.lookAt(cam.position); toBlackSun.copy(BLACK_SUN_POS).sub(cam.position);
            const d = Math.max(40.0, toBlackSun.length()); toBlackSun.divideScalar(d);
            skyUniforms.uBhDir.value.copy(toBlackSun); opalescentUniforms.uBhDir.value.copy(toBlackSun); skyUniforms.uShadowRad.value = Math.atan(26.2 / d);
            if (Walk.watching) { trailMat.opacity = 0; dropShadowGroup.visible = false; conjunctionTetherLine.visible = false; liveAscensionRing.visible = false; planets.forEach((p) => { p.leyLineMesh.visible = false; p.ghostLine.visible = p.ghostOrb.visible = false; p.gates.forEach((g) => { if (g.beaconBeam) g.beaconBeam.visible = false; }); }); }
          },
          look: { lift: 0.14, rim: 0.7, rimColour: 0xffd9a0, env: 0.75 }
        });
        if (Walk.watching) { skyUniforms.uStainedGlass.value = DITHER_MODES[2].stainedGlass; bhShaderUniforms.uPosterize.value = DITHER_MODES[2].stainedGlass; rtScene.texture.minFilter = rtScene.texture.magFilter = THREE.LinearFilter; hudHidden = true; planets.forEach((p) => p.group.children.forEach((o) => { if (o.geometry && /Torus/.test(o.geometry.type) && o.geometry.parameters.radius === 1.5) o.visible = false; })); }
      }

      let prevTime = performance.now();

      function animate(now) {`],
      ['        renderer.setRenderTarget(rtScene);\n        renderer.render(scene, camera);', '        const eye = window.Walk ? Walk.draw(dt) : camera;\n        renderer.setRenderTarget(rtScene);\n        renderer.render(scene, eye);'],
    ],
  },

  'cenote-of-the-bleeding-root': {
    patches: [
      ['        const walkSpeed = 30.0 * sprint;', '        const walkSpeed = window.Walk && Walk.watching ? Walk.speed : 30.0 * sprint * (window.Walk ? 0.2 : 1);'],
      ['        postUniforms.uGlitch.value = STATE.glitchIntensity;', '        postUniforms.uGlitch.value = STATE.glitchIntensity * (window.Walk ? Walk.R.glitch : 1);'],
      ['        postUniforms.uBeastPulse.value = STATE.beastPulse;', '        postUniforms.uBeastPulse.value = STATE.beastPulse * (window.Walk ? 0.35 : 1);'],
      ['      function animate() {\n        requestAnimationFrame(animate);\n', `      if (window.Walk) {
        const floorAt = (x, z) => { const y = getSupportSurfaceY(x, z); return y === null ? WATER_Y : y; }, proj = new THREE.Vector3(), lamp = new THREE.Vector3();
        Walk.realm({
          id: 'warlock-cenote', scene, camera, renderer, size: 1.9, near: 0.15, keep: '#gl-container',
          STATE, postUniforms, leviathan, gateWhack, HEART_POS, SCROLL_POS, glitch: 0, offering: () => triggerSapOffering(),
          feet: (v) => v.set(STATE.pos.x, STATE.pos.y - STATE.eyeHeight, STATE.pos.z),
          place: (p) => { STATE.pos.set(p.x, p.y + STATE.eyeHeight, p.z); STATE.vel.set(0, 0, 0); STATE.onGround = true; STATE.beastSmack.active = false; STATE.pitch = 0; },
          setDir: (d) => { STATE.yaw = Math.atan2(-d.x, -d.z); },
          getDir: (v) => v.set(-Math.sin(STATE.yaw), 0, -Math.cos(STATE.yaw)),
          ground: floorAt,
          air: () => STATE.beastSmack.active || (!STATE.onGround && Math.abs(STATE.vel.y) > 3),
          blocked: (x, y, z, r) => z > LANDSLIDE_BLOCK_Z - 1 - r || (Math.abs(x) < 0.7 + r && Math.abs(z + 26.4) < 0.7 + r && y < 4.6),
          before: (cam) => {
            // the lantern hangs a little ahead of him rather than inside his robe
            lamp.set(cam.position.x - STATE.pos.x, 0, cam.position.z - STATE.pos.z); const far = lamp.length(); lamp.multiplyScalar(Math.min(2.4, far * 0.6) / Math.max(0.01, far));
            playerLantern.position.set(STATE.pos.x + lamp.x, STATE.pos.y + 1.7, STATE.pos.z + lamp.z);
            visorEmberUniforms.uCamPos.value.copy(cam.position);
            proj.copy(HEART_POS).project(cam); postUniforms.uHeartUV.value.set(proj.x * 0.5 + 0.5, proj.y * 0.5 + 0.5, proj.z < 1 ? 1 : 0);
            proj.copy(SCROLL_POS).project(cam); postUniforms.uScrollUV.value.set(proj.x * 0.5 + 0.5, proj.y * 0.5 + 0.5, proj.z < 1 ? 1 : 0);
          },
          look: { lift: 0.22, rim: 1.1, rimColour: 0xff9a3c, env: 0.55, tint: 0xffe2c4 }
        });
        // full, soft resolution in place of the pixel and dither pass
        STATE.pixelPresets[STATE.pixelIdx] = { label: 'Clear', get scale() { return Walk.fine(window.innerWidth < 1000 ? 1.5 : 1.25); }, dither: 0, periphBlock: 1 };
        rebuildPixelRenderTarget();
      }

      function animate() {
        requestAnimationFrame(animate);
`],
      ['            col = acesFilm(col * 0.88);', '            col = acesFilm(col * ${window.Walk ? "2.1" : "0.88"});'],
      ['          minFilter: THREE.NearestFilter,\n          magFilter: THREE.NearestFilter,\n          format: THREE.RGBAFormat,\n          depthBuffer: true', '          minFilter: window.Walk ? THREE.LinearFilter : THREE.NearestFilter,\n          magFilter: window.Walk ? THREE.LinearFilter : THREE.NearestFilter,\n          format: THREE.RGBAFormat,\n          depthBuffer: true'],
      ['        renderer.setRenderTarget(pixelRT);\n        renderer.render(scene, camera);', '        const eye = window.Walk ? Walk.draw(dt) : camera;\n        renderer.setRenderTarget(pixelRT);\n        renderer.render(scene, eye);'],
    ],
  },

  'cathedral-of-the-pale-peak': {
    patches: [
      ['            const topSpd = player.onGround ?', '            const topSpd = window.Walk ? (Walk.watching ? Walk.speed : 12) : player.onGround ?'],
      // full resolution in place of 320 lines, and no coarser grid near the scroll
      ['            const res = CONFIG.resolutions[CONFIG.resIndex];\n            const aspect = window.innerWidth / Math.max(1, window.innerHeight);\n            const h = res.height, w = Math.max(160, Math.floor(h * aspect));\n\n            renderTarget', '            if (window.Walk) { const full = Math.round(window.innerHeight * Walk.fine(window.innerWidth < 1000 ? 1.6 : 1.35)); CONFIG.resolutions.forEach((r) => { r.height = full; }); CONFIG.minScrollPixelH = full; }\n            const res = CONFIG.resolutions[CONFIG.resIndex];\n            const aspect = window.innerWidth / Math.max(1, window.innerHeight);\n            const h = res.height, w = Math.max(160, Math.floor(h * aspect));\n\n            renderTarget'],
      ['                minFilter: THREE.NearestFilter,\n                magFilter: THREE.NearestFilter,\n                format: THREE.RGBAFormat,\n                stencilBuffer: false', '                minFilter: window.Walk ? THREE.LinearFilter : THREE.NearestFilter,\n                magFilter: window.Walk ? THREE.LinearFilter : THREE.NearestFilter,\n                format: THREE.RGBAFormat,\n                stencilBuffer: false'],
      ['                        vec2 snapUv = (pxCoord + 0.5) / uDynGrid;', '                        vec2 snapUv = ${window.Walk ? "wUv" : "(pxCoord + 0.5) / uDynGrid"};'],
      ['                        float levels = mix(34.0, 15.0, prox * 0.85);', '                        float levels = ${window.Walk ? "255.0" : "mix(34.0, 15.0, prox * 0.85)"};'],
      ['            grassHeight: 3.05,', '            grassHeight: window.Walk ? 1.35 : 3.05,'],
      ['        function animate() {\n            requestAnimationFrame(animate);\n', `        function handOver() {
            const p = player, tmp = new THREE.Vector3();
            Walk.realm({
                id: 'warlock-pale-peak', scene, camera, renderer, size: 2.5, near: 0.3, keep: '#app-root',
                player: p, CONFIG, scrollState, sharedUniforms, solidObstacles, boxPlatforms,
                feet: (v) => v.set(p.pos.x, p.pos.y - CONFIG.eyeHeight, p.pos.z),
                place: (q) => { p.pos.set(q.x, q.y + CONFIG.eyeHeight, q.z); p.vel.set(0, 0, 0); p.onGround = true; p.pitch = 0; },
                setDir: (d) => { p.yaw = Math.atan2(-d.x, -d.z); },
                getDir: (v) => v.set(-Math.sin(p.yaw), 0, -Math.cos(p.yaw)),
                ground: (x, z, y) => getSupportHeight(x, z, y === undefined ? 400 : y),
                air: () => !p.onGround && Math.abs(p.vel.y) > 4,
                blocked: (x, y, z, r) => { for (let i = 0; i < solidObstacles.length; i++) { const o = solidObstacles[i]; if ((x - o.x) ** 2 + (z - o.z) ** 2 < (o.r + r) ** 2 && y < getTerrainHeight(o.x, o.z) + 6) return true; } return false; },
                look: { lift: 0.2, rim: 0.9, rimColour: 0x9fe8ff, env: 0.55, tint: 0xd8e8ff }
            });
        }

        function animate() {
            requestAnimationFrame(animate);
`],
      ['            renderer.setRenderTarget(renderTarget);\n            renderer.render(scene, camera);', '            const eye = window.Walk ? Walk.draw(dt) : camera;\n            renderer.setRenderTarget(renderTarget);\n            renderer.render(scene, eye);'],
      ['            initWorld();\n            animate();', '            initWorld();\n            if (window.Walk) handOver();\n            animate();'],
    ],
  },

};
