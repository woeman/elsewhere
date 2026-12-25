// The Wander register for the web previews. One entry per world, in card order.
// A world signs up by filling in its entry here (see docs/wander/HOW-TO-REGISTER.md):
//   id        short id, lower case ("pale")
//   activity  the words on the card ("a drop on the Pale")
//   blurb     one line under it
//   url       the world's web preview, relative to this folder ("../pale-ski/index.html"); null = stand-in page
//   card      a picture for the card, relative to this folder (16:10 works best); null = painted card
//   art       which painted card to use while there is no picture
//   working   true while the name is a stand-in that Will hasn't picked
window.WANDER_WORLDS = [
  { id: "wend",   activity: "a rove on the Wend",       blurb: "Sail the longship, surf the swell, portal to another sea.",        url: "../../prototypes/wend/index.html", card: null, art: "sea" },
  { id: "pale",   activity: "a drop on the Pale",       blurb: "Fall from the saucer and ski the white slope to the bottom of the world.", url: "../pale-ski/index.html", card: "../pale-ski/card.jpg", art: "snow" },
  { id: "skate",  activity: "a sesh on the Orrery",     blurb: "Skate parks on planets orbiting a black hole.",                    url: "../planet-skate/index.html", card: null, art: "orbit", working: true },
  { id: "skate-lab", activity: "a session at Skate Lab", blurb: "Skate with the Commuter through a concrete plaza of rails and quarter pipes.", url: "../skate-lab/index.html", card: null, art: "concrete" },
  { id: "car",    activity: "a hoon on the Braes",      blurb: "Highland roads and white sea cliffs. Drive and the seasons turn.", url: "../car-world/index.html", card: null, art: "road",  working: true },
  { id: "horse",  activity: "a ride on the Fray",       blurb: "Ride Brannoch into battle on horseback.",                          url: "../fray-ride/index.html", card: null, art: "field", working: true },
  { id: "dragon", activity: "a soar on the Welkin",     blurb: "Fly a dragon up through the cloud sea.",                           url: "../dragon-flight/index.html", card: null, art: "cloud", working: true },
  { id: "space",  activity: "a burn through the Veil",  blurb: "Lift off in the Rebethan, punch through the clouds and the ozone layer, and look back at the world.", url: "../space-ascent/index.html", card: null, art: "space", working: true },
];
