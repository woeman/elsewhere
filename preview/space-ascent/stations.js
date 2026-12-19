// The Rebethan's cockpit radio. Each station sits on the dial at a frequency.
//
// Adding Cadence's tracks: put the audio files (mp3, ogg or wav) in the radio/ folder beside this
// page and list them under a station's `tracks`. A station with tracks plays them in order, looping,
// through the same old-radio sound (band-limited, warm, crackling). A station with no tracks falls
// back to its built-in generator (`gen`), which composes placeholder music live in the browser.
// You can also drag audio files onto the page while it runs: each one becomes a new station.

export const STATIONS = [
  {
    freq: 90.1, name: 'Lamplight 90.1', genre: 'Lo-fi elevated jazz · the home station',
    gen: 'jazz', tracks: [],
  },
  {
    freq: 94.7, name: 'Tidewell 94.7', genre: 'Slow ambient for long burns',
    gen: 'ambient', tracks: [],
  },
  {
    freq: 99.3, name: 'Low Orbit Bossa 99.3', genre: 'Bossa nova from a pirate relay',
    gen: 'bossa', tracks: [],
  },
  {
    freq: 104.5, name: 'Rust Dub 104.5', genre: 'Dub and echo from the shipyards',
    gen: 'dub', tracks: [],
  },
  {
    freq: 107.3, name: 'The Courier Beacon 107.3', genre: 'Navigation chimes and the ship\'s Morse call sign',
    gen: 'beacon', tracks: [],
  },
];

export const HOME = 0; // index of the home station: the radio starts here
export const BAND = [88.0, 108.0];
