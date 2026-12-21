/* Missions and contract lines (the achievements are in data/). What is behind them, and how they must sound: docs/design/09-world.md.
 * Loads after gdd-data.js. thread = id in threads, at = id in universe.galaxies. kind: collect | deliver | hunt | find (fly to a place).
 * Every mission comes from Earth Station Control, by relay; the further you are, the later and quieter it gets. */
GDD.story = {
  // Main chapters in order, one per galaxy, then side threads. A side thread's last mission gives its paint.
  threads: [
    { id: "milky", name: "Milky Way",   note: "From miner to the one who found the base." },
    { id: "ember",  name: "Ember Reach", note: "Two species, one war, the first Sunlighter map." },
    { id: "shroud", name: "Shroud",      note: "The relay grows slow. The Tesk know where the road goes." },
    { id: "halo",   name: "The Halo",    note: "Where the Sunlighters went. They are still going." },
    { id: "wakeful", name: "The Wakeful", side: true, paint: "red",   note: "Miners who left the companies with the ships." },
    { id: "umbra",   name: "The Umbra",   side: true,                 note: "They hear you in the dark." },
    { id: "hush",    name: "The Hush",    side: true, paint: "night", note: "What lives in the dark between stars." },
  ],
  // goal = the task in a few words (n = how many), place = system id for the map, pic = sprite shown when there is no story picture,
  // from = the Earth desk that asks (mining: the Mining Office, ore and quotas; control: traffic and security; survey: charts and finds), all by relay.
  // secret = Earth cannot know what it gives, so the reward shows as unknown. ask = what Earth tells you, learn = the line for your history page, gives = the technology it unlocks (it also needs a level).
  missions: [
    { thread: "milky", at: "milky", kind: "collect", from: "mining", name: "Night shift", goal: "Bring Iron to Earth Station", n: 115, place: "sol", pic: ["resource", "iron"],
      ask: "Bring 115 Iron to Earth Station, please. The cities on the water are cold, and the night shift has started wearing its coats indoors.", learn: "Earth stopped growing anything in the ground eighty years ago." },
    { thread: "milky", at: "milky", kind: "deliver", from: "control", name: "Past Mars", goal: "Carry the parts past Mars", place: "sol", pic: ["resource", "boards"],
      ask: "Carry these parts to the miners past Mars. They have not answered in a day. Probably the radio. Probably. Take the good parts.", learn: "They were fine. They were listening to something.", gives: "Jump drive" },
    { thread: "milky", at: "milky", kind: "collect", from: "mining", name: "Copper from the Narrows", goal: "Bring Copper", n: 200, place: "narrows", pic: ["resource", "copper"],
      ask: "200 Copper from the Narrows, please. The charts are old. Everyone who made them is older. Trust your eyes.", learn: "The Narrows were charted three hundred years ago. The charts were already wrong." },
    { thread: "milky", at: "milky", kind: "find",    from: "survey", name: "An impossible star", goal: "Fly to the impossible star", place: "fence", pic: ["resource", "quartz"],
      ask: "There is a system in the Fence our charts call impossible. Fly there and tell us we are wrong. Nobody here would mind being wrong.", learn: "Planets in exact rings. Moons at exact distances. Nobody makes that by accident." },
    { thread: "milky", at: "milky", kind: "hunt",    from: "control", name: "The Sieve", goal: "Destroy Wakeful in the Sieve", n: 5, place: "sieve", pic: ["ship", "mili"],
      ask: "The Wakeful have closed the Sieve. Open it. Earth is sorry it is you. Earth would like you to come back.", learn: "The Wakeful were not guarding the Sieve. They were guarding the road behind it." },
    { thread: "milky", at: "milky", kind: "find",    from: "survey", name: "A pulse in the Fence", goal: "Find the source of the pulse", secret: true, place: "fence", pic: ["resource", "relic"],
      ask: "Something in the impossible system sends a pulse every eleven minutes, for nobody. We do not like that it is for nobody. Go and look. Carefully, please.", learn: "Something older than Earth taught your ship a road through a black hole. It taught only yours.", gives: "Crossing black holes" },

    { thread: "ember",  at: "ember",  kind: "find",    name: "The other side", goal: "Look around the Kilns", place: "kilns", pic: ["resource", "aurelite"],
      ask: "We can still hear you. Barely. Tell us what you see.", learn: "Blue giants, and two kinds of station. Neither was built for people." },
    { thread: "ember",  at: "ember",  kind: "collect", name: "Something for home", goal: "Sell Aurelite", n: 200, place: "kilns", pic: ["resource", "aurelite"],
      ask: "Earth has never held Aurelite. Sell 200 at any station that takes it. The relay carries Lode.", learn: "The Krett and the Wenna both bought it. Neither asked where you came from." },
    { thread: "ember",  at: "ember",  kind: "hunt",    name: "Three, then four", secret: true, goal: "Leave before the fifth Krett", place: "trikk", pic: ["resource", "lens"],
      ask: "The relay picked up a pack near your ship. Three of them. Then a fourth. Leave before the fifth.", learn: "One Krett calls the next. They do not chase. They wait.", gives: "Shard Laser" },
    { thread: "ember",  at: "ember",  kind: "find",    name: "Slowly, in Wehla", secret: true, goal: "Reach the heart of Wehla", place: "wehla", pic: ["resource", "cryonite"],
      ask: "Something spins between the rocks in Wehla. Go in slowly. Come out slower.", learn: "The Wenna were here first. The Krett cut their webs and never left.", gives: "Silk Cargo" },
    { thread: "ember",  at: "ember",  kind: "find",    name: "The Burn", goal: "Fly through the Burn", place: "burn", pic: ["resource", "core"],
      ask: "Our instruments read radiation and wreckage. We read a war.", learn: "They have fought here for fifty thousand years. Neither side remembers why." },
    { thread: "ember",  at: "ember",  kind: "find",    name: "A map in the wrecks", goal: "Follow the pattern", place: "burn", pic: ["resource", "relic"],
      ask: "Your lab found the same pattern in wrecks of both sides. Follow it.", learn: "A Sunlighter star map. It points through the Swallow, and past it." },

    { thread: "shroud", at: "shroud", kind: "find",    name: "Out of the dark", goal: "Find a way out of Lohun's dark", place: "lohun", pic: ["resource", "voidglass"],
      ask: "The relay takes hours now. Fly carefully. We will hear about it later.", learn: "You came out where the light ends. Something here does not want it back." },
    { thread: "shroud", at: "shroud", kind: "find",    name: "Lights off", secret: true, goal: "Cross Lohun with your lights off", place: "lohun", pic: ["resource", "voidglass"],
      ask: "Something in Lohun attacks anything that shines. Turn yours off and drift.", learn: "The Oolm grew in the dark at the rim of the light. They never wanted it brighter.", gives: "Lightless Drive" },
    { thread: "shroud", at: "shroud", kind: "deliver", name: "A book for the lab", goal: "Buy a Tesk book", place: "setik", pic: ["resource", "boards"],
      ask: "The Tesk sell books in every language. Buy one. The lab will do the rest.", learn: "The Tesk keep accounts of everyone. Their oldest page is about somebody who left." },
    { thread: "shroud", at: "shroud", kind: "collect", name: "To keep the relay", goal: "Bring Pyrax to Setik", n: 150, place: "setik", pic: ["resource", "pyrax"],
      ask: "The relay needs Pyrax to keep reaching you. Bring 150 to Setik. We would like to keep talking.", learn: "Earth is two days behind you now. You are not behind anyone." },
    { thread: "shroud", at: "shroud", kind: "deliver", name: "The Tesk price", goal: "Bring Oolm Gel to the Tesk", place: "setik", pic: ["resource", "gel"],
      ask: "The Tesk will sell a key to the Leaving. They want what the Oolm leave behind. Bring it to them.", learn: "The Leaving is the road the Sunlighters took. The Tesk watched them go and wrote it down.", gives: "Seal Key" },
    { thread: "shroud", at: "shroud", kind: "find",    name: "Go on", goal: "Fly to the Leaving", place: "leaving", pic: ["resource", "voidglass"],
      ask: "If this reaches you, we are proud of you. Go on.", learn: "The next map is in the Halo." },

    { thread: "halo",   at: "halo",   kind: "find",    name: "The Leaving", goal: "Cross the Leaving", place: "threshold", pic: ["resource", "nexium"],
      ask: "This is a recording. Go where they went.", learn: "A galaxy where every system is perfect, and nobody is home." },
    { thread: "halo",   at: "halo",   kind: "find",    name: "The second base", goal: "Find the second base", place: "berth", pic: ["resource", "relic"],
      ask: "The relay found a shape like the base in the Fence. Larger. Colder.", learn: "They left bases the way we leave footprints." },
    { thread: "halo",   at: "halo",   kind: "collect", name: "What they built with", goal: "Bring Nexium to a station", n: 100, place: "berth", pic: ["resource", "nexium"],
      ask: "Bring 100 Nexium to the nearest station. Earth wants to hold something they made.", learn: "Nexium only forms where a star was moved." },
    { thread: "halo",   at: "halo",   kind: "find",    name: "Further", goal: "Follow the last map", place: "halo", pic: ["resource", "relic"],
      ask: "The last map points past the Halo. There is no road there yet.", learn: "They are still going. So can you." },

    { thread: "wakeful", at: "milky", kind: "hunt",   name: "Raiders at the belt", goal: "Destroy the Wakeful ship", n: 1, place: "sol", pic: ["ship", "mili"],
      ask: "A Wakeful ship is stripping the belt near Mars. Make it stop.", learn: "The Wakeful were miners once. They left the companies and took the ships." },
    { thread: "wakeful", at: "milky", kind: "find",   name: "Where they sleep", goal: "Find their place", place: "lastlight", pic: ["ship", "bigs"],
      ask: "The Wakeful have a place without a station. Look at it. Touch nothing.", learn: "They live in their ships and never dock again." },
    { thread: "wakeful", at: "milky", kind: "hunt",   name: "Oru, again", goal: "Destroy Oru", n: 1, place: "fence", pic: ["ship", "bigs"],
      ask: "Destroy a pilot called Oru. He will be back. He always is.", learn: "He laughed and said: not at the station. Please." },
    { thread: "wakeful", at: "milky", kind: "hunt",   name: "The quiet one", goal: "Destroy the quiet one", n: 1, place: "fence", pic: ["ship", "maxf"],
      ask: "She shut a station down for eleven minutes. Stop her before she learns to do it longer.", learn: "She wanted Earth to hear how quiet it is out here." },

    { thread: "umbra",  at: "shroud", kind: "find",    from: "survey", name: "A voice in the dark", goal: "Find the voice in Uloh", place: "uloh", pic: ["resource", "voidglass"],
      ask: "The relay picks up a voice in Uloh. It is not a radio. It is your engines, played back. Go and look.", learn: "The Umbra hear ships the way we see them. To them you are loud." },
    { thread: "umbra",  at: "shroud", kind: "find",    from: "control", name: "Their harbour", goal: "Dock at the Umbra harbour, engines low", place: "uloh", pic: ["resource", "cryonite"],
      ask: "The Umbra will open their harbour to a quiet ship. Fly in with your engines low.", learn: "Inside, nobody speaks. They listen to the station breathe." },
    { thread: "umbra",  at: "shroud", kind: "hunt",    from: "control", name: "The Listener", goal: "Clear the Umbra lair", n: 1, place: "uloh", pic: ["resource", "core"],
      ask: "The Umbra ask for one thing. Something in their lair listens too well. Make it stop listening.", learn: "They thanked you without a sound. The station was louder for a while." },

    { thread: "hush",   at: "shroud", kind: "find",    name: "A missing sun", goal: "Find the missing sun", place: "hollow", pic: ["resource", "voidglass"],
      ask: "The charts show a sun here. Go and see who is wrong.", learn: "It is still warm where it was." },
    { thread: "hush",   at: "shroud", kind: "hunt",    name: "What is left", goal: "Drive one of the Hush off", n: 1, place: "hollow", pic: ["ship", "drone"],
      ask: "Drive one of them off and let the lab look at what falls.", learn: "Every piece came from somebody else's ship." },
    { thread: "hush",   at: "shroud", kind: "collect", name: "Glass that hums", goal: "Bring Voidglass", n: 200, place: "hollow", pic: ["resource", "voidglass"],
      ask: "Voidglass grows where the Hush has been. Bring 200, and do not hum back.", learn: "The Krett, the Wenna, the Oolm and the Tesk all have a word for it. It means the same." },
    { thread: "hush",   at: "halo",   kind: "find",    name: "It is polite", goal: "Stop. Lights off. Wait.", place: "berth", pic: ["ship", "hive"],
      ask: "Stop your engines. Turn off your lights. Wait.", learn: "It asked where the rest of you are." },
  ],

  // Endless side jobs. from: earth (Milky Way) or station (alien stations, readable once you know their language). {n} {ore} {place} {ship} are filled in by the game.
  contracts: [
    { from: "earth",   kind: "collect", line: "{n} {ore} for the cities on the water. They will not say thank you. We will." },
    { from: "earth",   kind: "deliver", line: "Carry {n} {ore} to {place}. Somebody there is waiting for it." },
    { from: "earth",   kind: "hunt",    line: "A {ship} is shooting at miners near {place}. Make it stop." },
    { from: "earth",   kind: "collect", line: "{n} {ore}. Earth is building something. Earth is always building something." },
    { from: "earth",   kind: "deliver", line: "{n} {ore} to {place}. The night shift starts without it." },
    { from: "station", kind: "collect", line: "{n} {ore}. Price fair. Questions none." },
    { from: "station", kind: "hunt",    line: "{ship} near {place}. Remove. Payment after." },
    { from: "station", kind: "deliver", line: "Carry {n} {ore} to {place}. Do not open." },
  ],
  // The intro film (the safety film, user 2026-12-22): seven shots of about 3 s on the first start, a tap skips it; the game's own models, one line each.
  intro: [
    { shot: "The Nano on the dock, clean", line: "Safety first. Welcome to your first day." },
    { shot: "It lifts off, a marker blinks ahead", line: "Tap where you want to go. The ship knows the rest." },
    { shot: "From below: the belly opens, ore rises in", line: "Tap a rock. Ore goes up. Pilots do not." },
    { shot: "The station, a crate, a module slides into the grid", line: "Sell the ore, buy a module, fit it where it fits." },
    { shot: "Dark hulls drift behind a rock; one turns", line: "If a ship is resting, let it rest." },
    { shot: "A beam, a small explosion", line: "In a disagreement, use the beam. Politely." },
    { shot: "A stamp: APPROVED", line: "Earth is cold. Bring something back." },
  ],
};

// The achievements and the six sides of the honeycomb live in data/ (achievements.json, achkinds.json: the game reads them, 2026-12-12). The pages keep the shape they had:
// when = [the number the game counts, the goal].
GDD.story.kinds = GDD.achkinds;
GDD.story.achievements = GDD.achievements.map(a => ({ ...a, when: [a.counter, a.goal] }));
