# Cadence tracks for the Pale

The Pale makes its own music live (liquid DnB and prog metal). To use tracks rendered in Cadence
(woeman/cadence) instead, drop the audio files in this folder and list them in `manifest.json`:

```json
{
  "tracks": [
    { "style": "ufo",   "file": "saucer-liquid.mp3" },
    { "style": "dnb",   "file": "pale-liquid-dnb.mp3" },
    { "style": "metal", "file": "pale-prog-metal.mp3" }
  ]
}
```

- `style` is when the track plays: `ufo` in the saucer, then while riding `dnb` and `metal`
  alternate (an avalanche forces `metal`). Several tracks per style are fine; one is picked at random.
- Files loop and crossfade when the style changes. MP3, OGG or WAV.
- With an empty `tracks` list (as now) the live synth plays.
- A page can also hand over tracks at run time: `window.ElsewhereMusic.use(manifest, baseUrl)`.
