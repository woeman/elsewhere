// MECHANICS + WORDS: the Rally Hall line-up, oldest first. Looks live in legends-art.js under the
// same id. Handling uses the same keys as catalog.js; every one is a rally car, so they are soft,
// long-travel and happy on gravel. Real cars for Will's private prototype (see README).
//
// feat: the one line on the placard. crew: who drove it to that result.

export const LEGENDS = [
  { id: 'mini', name: 'Mini Cooper S', year: 1964, team: 'BMC works team', crew: 'Paddy Hopkirk · Henry Liddon', feat: 'Beat the big cars to win the Monte Carlo Rally outright.', mass: 680, power: 4.6, top: 160, grip: 0.92, dirtGrip: 0.96, drive: 0.0, slide: 0.45, assist: 0.75, downforce: 0.0, susp: 0.9, sound: 'inline4old' },
  { id: 'alpine', name: 'Alpine-Renault A110 1800', year: 1973, team: 'Alpine-Renault', crew: 'Jean-Claude Andruet · "Biche"', feat: 'Won the Monte on its way to the first ever World Rally Championship for makes.', mass: 720, power: 7.0, top: 200, grip: 0.95, dirtGrip: 0.95, drive: 1.0, slide: 0.75, assist: 0.6, downforce: 0.0, susp: 0.85, sound: 'inline4' },
  { id: 'stratos', name: 'Lancia Stratos HF', year: 1976, team: 'Alitalia Lancia', crew: 'Sandro Munari · Silvio Maiga', feat: 'The first car built only to win rallies. Three makes titles in a row, 1974 to 1976.', mass: 900, power: 9.5, top: 220, grip: 0.98, dirtGrip: 0.94, drive: 1.0, slide: 0.8, assist: 0.55, downforce: 0.05, susp: 0.85, sound: 'v6' },
  { id: 'escort', name: 'Ford Escort RS1800', year: 1981, team: 'Rothmans Rally Team', crew: 'Ari Vatanen · David Richards', feat: 'Rear-drive and sideways everywhere: Vatanen\'s drivers\' title.', mass: 980, power: 8.0, top: 200, grip: 0.95, dirtGrip: 0.97, drive: 1.0, slide: 0.85, assist: 0.6, downforce: 0.0, susp: 0.95, sound: 'inline4' },
  { id: 'lancia037', name: 'Lancia 037 Rally', year: 1983, team: 'Martini Lancia', crew: 'Walter Röhrl · Christian Geistdörfer', feat: 'The last rear-drive car to win the makes title, beating the four-wheel-drive Audis.', mass: 960, power: 10.5, top: 225, grip: 1.02, dirtGrip: 0.92, drive: 1.0, slide: 0.75, assist: 0.6, downforce: 0.15, susp: 0.85, sound: 'inline4' },
  { id: 'quattro', name: 'Audi Sport quattro S1 E2', year: 1985, team: 'Audi Sport', crew: 'Walter Röhrl · Christian Geistdörfer', feat: 'Group B at full roar: five cylinders, wings and four driven wheels. Won San Remo.', mass: 1090, power: 15.0, top: 230, grip: 1.0, dirtGrip: 1.0, drive: 0.55, slide: 0.6, assist: 0.65, downforce: 0.3, susp: 0.95, sound: 'turbo5' },
  { id: 'p205', name: 'Peugeot 205 Turbo 16 E2', year: 1985, team: 'Peugeot Talbot Sport', crew: 'Timo Salonen · Seppo Harjanne', feat: 'Mid-engined, four-wheel drive and light: back-to-back makes titles, 1985 and 1986.', mass: 940, power: 14.0, top: 220, grip: 1.0, dirtGrip: 1.0, drive: 0.6, slide: 0.65, assist: 0.65, downforce: 0.25, susp: 1.0, sound: 'inline4' },
  { id: 'delta', name: 'Lancia Delta HF Integrale', year: 1992, team: 'Martini Lancia', crew: 'Didier Auriol · Bernard Occelli', feat: 'The boxy hatch that won six makes titles in a row, 1987 to 1992.', mass: 1200, power: 11.5, top: 215, grip: 1.0, dirtGrip: 1.0, drive: 0.53, slide: 0.55, assist: 0.7, downforce: 0.2, susp: 1.0, sound: 'inline4' },
  { id: 'celica', name: 'Toyota Celica GT-Four ST185', year: 1993, team: 'Toyota Castrol Team', crew: 'Juha Kankkunen · Nicky Grist', feat: 'The white, red and green Castrol Celica: Kankkunen\'s fourth drivers\' title.', mass: 1200, power: 11.5, top: 215, grip: 1.0, dirtGrip: 1.0, drive: 0.5, slide: 0.55, assist: 0.7, downforce: 0.2, susp: 1.0, sound: 'inline4' },
  { id: 'impreza', name: 'Subaru Impreza 555', year: 1995, team: '555 Subaru World Rally Team', crew: 'Colin McRae · Derek Ringer', feat: 'Blue, yellow, gold wheels and a flat-four burble: McRae\'s title.', mass: 1230, power: 11.5, top: 215, grip: 1.0, dirtGrip: 1.02, drive: 0.55, slide: 0.6, assist: 0.7, downforce: 0.25, susp: 1.0, sound: 'flat4' },
  { id: 'corolla', name: 'Toyota Corolla WRC', year: 1999, team: 'Toyota Castrol Team', crew: 'Didier Auriol · Denis Giraudet', feat: 'Castrol colours again: Toyota\'s makes title before they left for Formula 1.', mass: 1230, power: 12.0, top: 215, grip: 1.02, dirtGrip: 1.0, drive: 0.52, slide: 0.55, assist: 0.72, downforce: 0.3, susp: 1.0, sound: 'inline4' },
  { id: 'lancer', name: 'Mitsubishi Lancer Evolution VI', year: 1999, team: 'Marlboro Mitsubishi Ralliart', crew: 'Tommi Mäkinen · Risto Mannisenmäki', feat: 'Red with white: the fourth of Mäkinen\'s four titles in a row, 1996 to 1999.', mass: 1230, power: 12.0, top: 215, grip: 1.02, dirtGrip: 1.0, drive: 0.55, slide: 0.6, assist: 0.7, downforce: 0.3, susp: 1.0, sound: 'inline4' },
  { id: 'p206', name: 'Peugeot 206 WRC', year: 2003, team: 'Marlboro Peugeot Total', crew: 'Marcus Grönholm · Timo Rautiainen', feat: 'The little Peugeot won three makes titles in a row, 2000 to 2002, with Grönholm champion twice.', mass: 1230, power: 12.5, top: 215, grip: 1.04, dirtGrip: 1.0, drive: 0.52, slide: 0.55, assist: 0.72, downforce: 0.35, susp: 1.0, sound: 'inline4' },
  { id: 'xsara', name: 'Citroën Xsara WRC', year: 2004, team: 'Citroën Total', crew: 'Sébastien Loeb · Daniel Elena', feat: 'The first of Loeb\'s nine drivers\' titles in a row.', mass: 1230, power: 12.5, top: 215, grip: 1.05, dirtGrip: 1.0, drive: 0.52, slide: 0.5, assist: 0.75, downforce: 0.35, susp: 1.0, sound: 'inline4' },
  { id: 'polo', name: 'Volkswagen Polo R WRC', year: 2013, team: 'Volkswagen Motorsport', crew: 'Sébastien Ogier · Julien Ingrassia', feat: 'Champion in its first season, then three more in a row.', mass: 1200, power: 13.5, top: 220, grip: 1.06, dirtGrip: 1.02, drive: 0.52, slide: 0.5, assist: 0.75, downforce: 0.45, susp: 1.0, sound: 'inline4' },
  { id: 'yaris', name: 'Toyota GR Yaris Rally1', year: 2022, team: 'Toyota Gazoo Racing', crew: 'Kalle Rovanperä · Jonne Halttunen', feat: 'Hybrid Rally1 power: Rovanperä became the youngest world champion at 22.', mass: 1260, power: 15.0, top: 225, grip: 1.08, dirtGrip: 1.02, drive: 0.52, slide: 0.5, assist: 0.75, downforce: 0.55, susp: 1.0, sound: 'inline4' },
].map(c => ({ ...c, bay: 'legend' }));

export const HALL_WORDS = {
  title: 'The Rally Hall',
  subtitle: 'Through the door at the back of the rally bay',
  blurb: 'Sixteen rally legends, oldest first. Pick one and take it out on the Braes.',
  enter: 'Rally Hall',
  drive: 'Take it out on the Braes',
  back: 'Back to the garage',
  sign: 'THE RALLY HALL',
};
