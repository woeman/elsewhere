// ============================================================================
//  THE WEND — WORDS
//  The seafarer's barks, the title cards and the trick names. Writers (Grok,
//  ChatGPT, Will) can rewrite anything here without touching the game.
//  {sea} is replaced with the current sea's name, {trick} with a trick.
// ============================================================================

export const LINES = {
  // Shown on the title card. Will: the warlock, bored in his quarters, goes for a rove.
  intro: [
    'The warlock was bored in his quarters. So he went for {verbLower} on {sea}.',
    'Too many candles, not enough horizon. The warlock goes for {verbLower} on {sea}.',
    'The castle was quiet enough to hear dust land. {verb} on {sea}, then.'
  ],

  // PLACEHOLDER seafarer (Meshy model to come). Drunk, Norse, and fluent in a
  // sea-tongue nobody else has ever heard.
  seafarerName: 'The Seafarer',
  idle: [
    "Skål! Mind the scuppergrout, she's slick as a herring's conscience.",
    "Haul the bunt-wimble, warlock! No, the other bunt-wimble.",
    "I've sailed {sea} for forty winters and she's never once been where I left her.",
    "That's not fog, that's the sea thinking.",
    "Never trust a wave with a name. Or a man without a tankard.",
    "Reef the gloaming-sheet! ...I don't know what that is either. Sounded right.",
    "My grandmother was a figurehead. Lovely woman. Very wooden.",
    "Starboard is the side with the beer on it. Remember that.",
    "Fair winds and a full horn! Mostly the horn.",
    "If the whirlpools start singing, don't sing back. Learned that the hard way.",
    "She's heeling like a drunk at a wedding. Like me at a wedding.",
    "Bilge-tide's coming. Can smell it in me beard.",
    "Albatross! Good luck, that. Unless it looks at you funny.",
    "Hoy! Ease the frumple-line, she's starting to wallow.",
    "In my day we steered with oars. And shouting. Mostly shouting.",
    "The Wend, the Hush, the Brine. Same sea, different moods. Like my wife.",
    "Keep the skerries on the larboard and the krakens on the ... somewhere else.",
    "Is it me, or is the horizon wobbling? ...It's me.",
    "Lash the mizzen-sorrow, lad, there's weather in the wishbones.",
    "Sea's calm as a sleeping troll. Which is to say, don't poke it.",
    "Pass the grog-ladle! The good one, with the teeth marks.",
    "I once traded a goat for a compass. Compass only points at goats now.",
    "Gunwale's dry, deck's wet, I'm both. Perfect sailing.",
    "There be islands out there that only show up on Tuesdays."
  ],
  boardOff: [
    "Off he goes on a plank! The sea'll have your trousers, warlock!",
    "Surfing? On {sea}? Fine. I'll keep her pointed at you. Roughly.",
    "Plank-dancing! My uncle did that once. We called it drowning."
  ],
  boardOn: [
    "Back aboard! Dripping on my good deck.",
    "Welcome back, you soggy wizard. Have a horn.",
    "Hah! The sea spat you back. She does that with me too."
  ],
  trickBig: [
    "ODIN'S EYEPATCH! Do it again!",
    "Hah! The pixies are drunker than me now!",
    "That was a {trick}! I've never seen a {trick}! I don't know what a {trick} is!",
    "Skål to that! SKÅL!",
    "The fish are applauding. With their faces."
  ],
  bail: [
    "Ohhh, she ate you. Spat out your dignity, though.",
    "Splash! That's three points for the sea.",
    "Wipeout! Don't worry, the bottom's miles away."
  ],
  whirlpool: [
    "WHIRLPOOL! Hard over! Gale, warlock, call a gale!",
    "She's going round like a cup at closing time!",
    "Don't look down the hole. Never look down the hole."
  ],
  creature: {
    serpent: ["Serpent! Big lad! Don't make eye contact!", "That's the Lindworm of the Wend. Owes me money."],
    whale: ["WHALE HO! Or... something wearing a whale.", "Look at the size of her! She's got her own weather!"],
    kraken: ["ARMS! Too many arms! Keep your fingers in the boat!", "Kraken! She's only curious. Probably. Row anyway."]
  },
  albatross: ["Albatross off the bow! Good omen. Lovely bird. Never lends you money."],
  ramp: ["You're bending the sea into a ramp? Have you been at my grog?", "A wave like a hill. Witchery!"],
  bowl: ["A bowl in the sea! I'll put soup in it later."],
  roller: ["Big roller coming, and you made it! Ride it, you mad wizard!"],
  isle: ["Land ho! Probably. Could be a whale sleeping.", "Skerries! Lovely rocks, terrible pillows."],

  // Messages in bottles, bobbing on the Wend. Sail or surf through one to read it.
  bottles: [
    "If found, return to the Wend. She knows where you live.",
    "Day forty. The islands move when I blink. I have stopped blinking.",
    "The kraken is ticklish under the third arm. Do not ask how I know.",
    "Grog, the proper way: rain, regret, one boot. Stir with the boot.",
    "The Hush hears what you think. Think quietly.",
    "X marks the spot. The spot has moved. The X is furious.",
    "I taught an albatross to read. Now it won't carry my letters. Says they're beneath it.",
    "The Brine took my ship, my crew and my left sock. I want the sock back.",
    "Whirlpools are only the sea yawning. Don't be there when it swallows.",
    "The pixies aren't following you. You're following them.",
    "There's an island shaped like a warlock's hat out here. Don't land on it. It lands on you.",
    "Skål to whoever finds this. Drink responsibly. I didn't."
  ],
  // How the seafarer is getting on. He drinks to every big trick.
  drunk: ['sober-ish', 'merry', 'sozzled', 'three sheets to the wind', 'legless'],
  toast: ["A toast! To the plank-dancer!", "SKÅL! *glug glug glug*", "That one deserves a horn. Two horns. Pass the barrel."],

  // Trick names (also the moves table in game.js uses these ids).
  tricks: {
    kickflip: 'Kickflip', heelflip: 'Heelflip', treflip: '360 Flip', hardflip: 'Hardflip',
    ghettobird: 'Ghetto Bird', shuvit: 'Pop Shove-it', impossible: 'Impossible', bigspin: 'Bigspin'
  },
  spins: { 180: 'Frontside 180', 360: '360', 540: '540', 720: '720', 900: '900' },
  combo: ['Nice', 'Sick', 'Gnarly', 'Witchy', 'Unholy', 'Odin-tier', 'Mythic']
};
