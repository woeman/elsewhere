// Watch me play · Planet Skate. Nothing here runs without ?watch in the address.
if (window.Watch) {
  const W = window.Watch;
  try {
    window.SkateCore = window.SkateCore || { clamp: (x, a, b) => Math.max(a, Math.min(b, x)), wrap: a => Math.atan2(Math.sin(a), Math.cos(a)) };
    const { makeFilm } = await import('./watch/film.js'), { makeStyles } = await import('./watch/session.js');
    const film = await makeFilm(new URL('../shared/models/Commuter.glb', location.href).href), run = makeStyles(W, film);
    W.plays('planet-skate', { styles: run.styles }); W.g.film = film; W.g.run = run; W.begin();
    let last = performance.now(); const loop = now => { requestAnimationFrame(loop); const dt = Math.min(.05, Math.max(0, (now - last) / 1000)); last = now; if (dt > 0) { film.pace(dt * 1000); run.tick(dt); W.shoot(film.cam, dt); } }; requestAnimationFrame(loop);
  } catch (e) { W.fail(e); }
}
