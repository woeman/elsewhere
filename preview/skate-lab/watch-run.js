// Watch me play · Skate Lab. Nothing here runs without ?watch in the address.
if (window.Watch) {
  const W = window.Watch;
  try {
    await import('./watch/brain.js');
    const { makeFilm } = await import('./watch/film.js'), { shots, camState, sees } = await import('./watch/shots.js'), { makeStyles } = await import('./watch/session.js');
    const film = await makeFilm(W.g.park, new URL('../shared/models/Commuter.glb', location.href).href);
    W.plays('skate-lab', { styles: makeStyles(W, film, shots, camState, sees) });
    W.g.film = film; window.SkateFilm = film; W.begin();
  } catch (e) { W.fail(e); }
}
