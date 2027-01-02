# To do: what the user found while playing, 2026-12-30

In this order. Several at a time, one build, one check at the end; what does not pass or wants polish is written down here and not chased at once (asked for by the user, few tokens left this week).

## 1. Broken: first
- [x] **Saving.** After leaving the game in chapter 2 Ren is back in the first village at the end of chapter 1, though what he has done in chapter 2 is kept. He must go on where he was (place, horse).
- [x] **The bow vanishes** somewhere in chapter 2, surely gone near the hunter; there **the sword could not be drawn any more** either. Before that the user went through the forest village and talked with everybody. Place unknown.
- [x] **The horse** must stay where it is left. It comes only when C is pressed, then from anywhere, also past the gate and its guards.
- [x] No "Space: over it" on the screen at everything that can be vaulted.

## 2. Unclear while playing
- [x] **E at a beaten or dead man** does everything (arrows, tie, money) and nobody knows what comes. Agreed with the user: one press does one thing and is named before it ("E  Take 12 arrows", then "E  Search for money"; alive: "E  Tie him"), what was gained is told after it with its number, and "Hold left button  Execute" stands there whenever it is possible.
- [x] **Map of the forest.** The old man at the beginning of chapter 2 (the charcoal burner Mosuke) says at the end of his talk that a map lies in his house that will help. Ren goes in, takes it, and M shows the new land.
- [x] **A bench can be sat on** (the hunter's). Is he on it, he sits to one side and Ren beside him; is he not, Ren sits in the middle. A bench is there to be used, not only to be jumped over.

- [x] **The help in the corner (H) goes away.** All keys and what each does belong into the pause: Settings, with a page of its own (system, help). The user always plays with it hidden; until then do not care what it covers.

## 3. Water
- [x] Parts of the stream hang in the air.
- [x] (built, waits for judgement) It does not look like water ("horrible"). Real: reflections, one sees through it to the bed, movement, foam at stones and banks. In the manner of the beautiful words the user wrote at the beginning: read them again first (`Docs/Story.md`, the first messages).

## 4. The bag (inventory)
- [x] Seen from Ren's own eyes, as he looks down at it; not from the other side.
- [x] First a list of everything that can be carried in the whole game, now and later: money, arrows, comb, child's sandal, map, scroll, old knife, the hunter's knife, pelts of wolf, pelts of bear, fangs, meat. Each has its own place and its own most that is shown.
- [x] Laid out as if it were full of all of it, so that it is tidy with little and with much. Now the arrows lie askew on the mat and half inside the bag.
- [x] A mouse pointer while it is open. What it points at lights up and tells: its name, how many, what it is for.
- [x] One is seen as one, two as two, up to the most: pelts 5 of a kind, fangs 3. Above it the pile stays and only the number tells (12 pelts: five are seen, "12" is written). Never 300 drawn, it would weigh on the game.
- [x] The child's sandal in it while Ren has it. The user never saw it: he has it only when Daikichi was killed and the sandal taken, until Gohei gets it. The game must tell when it is taken.
- [x] Pelts, fangs, meat and both knives have their place and are drawn; where they come from is part 5.
- [ ] The sandal lies there when Ren has it; that it is told when he takes it was only read in the code (`Find.Sandal`), not looked at again.

## 5. Skinning
- [x] An old knife early, before the wolves (in the ruined house or so): pelts taken with it are poor.
- [x] After the eyes are shut the knife goes on (same E): pelt, fangs, meat.
- [x] The hunter, saved, gives his own knife and teaches it; the bear is then skinned well.
- Built 2026-12-30, waits for the judgement of the user. Nothing can be sold or cooked yet, and nobody asks for a pelt.

## 6. The user's models that are not used yet
- [x] The house of the hunter: the pelts of bear and wolf on the wall, on the frame, on his bed and folded on the bench.
- [x] (waits for judgement) Hunter: his vest.
- [x] (hat, cape, fire basket, stolen goods are in; `Armour/*` and `Weapons/Tachi` are still unused, perhaps for the fort) Forest village: straw hat, straw cape and the other models that were sent. Nothing uses yet, by a search of the generators: `Clothes/HunterVest`, `Clothes/StrawCape`, `Headwear/StrawHat`, `Props/FireBasket`, `Props/StolenGoods`, `Weapons/Tachi` with scabbard, `Armour/*` (chest, collar of fur, shoulders: Raizo).

## 6b. Found by the user while playing (2027-01-02), to be put right
- [x] (waits for judgement) **Arrow stuck in a body.** In the camp of the bandits he shot the archer dead. E to take the arrow out: Ren walked up, stood stuck for a while, came loose without the arrow; after that neither the arrow could be taken nor the man finished. Probably no room to stand where `Plucking` sends him.
- [x] (waits for judgement) **Changing his mind.** E to drag and tie somebody, regretted a second later: the right mouse button lets go of it.
- [x] (waits for judgement) **Wolves in the air at the bridge.** Ren on the horse on the bridge, the wolves under it: coming out of the stream they floated above him. Afterwards their eyes could not be shut nor the pelts taken.
- [x] (waits for judgement) **Getting on the horse breaks a conversation.** With Daikichi: on the horse in the middle of the talk, he never drew, got stuck and sat down again, a whole part was skipped. Holds for every conversation and scene: no getting on while it lasts, or it goes on properly.
- [x] (waits for judgement) **The user's models on the people.** The hunter his vest (and what else was made for him), everybody who has a model of his own gets it; small things (straw hat, cape) also for ordinary people of the villages. The fort is no limit: it is not built yet, and what suits it (the armour) may be used there.

## 7. Later
- [ ] Frames near the bridge (piece 2 of the forest): 54 a second with the first mirror; made cheaper since, but the later measurement was useless, the whole computer was slow. Measure once with the charger in and the computer cool: `-forest <folder>` with and without `-nomirror`.
- [x] (waits for judgement) The forest village as a real village on the road: fence and gates; not everybody goes through the gate, sometimes they send him round the village (so there must be a way round).
- [x] (waits for judgement) Wolves attack the horse if Ren rides on (`Docs/Later.md`).
- [ ] Hand on the eye of a dead animal: look at it in the game. General checks not run since the hunt: bow, forest, practice, bandits, forest village, all tests.
- [x] (waits for judgement) The hunter teaches the held breath: nearer and slow time while Ren aims.
- [ ] The fort at the end of the cedar road, in parts; the course was agreed with the user on 2027-01-02:
  - [x] (waits for judgement) The place, very large (the user's wish): land, moat, walls, gates, towers, hall, keep.
  - [x] (waits for judgement) What fills it: guards who let him through (a drawn sword makes them fight), five people, stable with horses, tavern, tents; the keep is open and has a place for Raizo.
  - [ ] (approved by the user on 2027-01-02) The guards do NOT let him in. Ways in: strike down the one who goes round outside unseen and take his clothes and hat; the back door a spared Daikichi opens; by force, bow first. Raizo expected him all the same: two cups. Changes `Garrison`, which lets him in now.
  - [ ] (the user's wish, 2027-01-02) Night at the fort: by day it is hard, by night only two stand guard and the rest sit drunk by their tents, so that sneaking is easier. Ren waits for the night at a place outside the walls (our proposal: a small fire in the wood, E), and can wait for the morning there too.
  - [ ] Raizo (the user's armour, fur collar and tachi): two cups by the fire, glad to see the boy from the gate, until he sees the sword without its cloth. The duel: heavy cuts, little guard. On his knees he tells of the master's hands.
  - [ ] Sheathe and he lives, hold the button and he dies (Ren's neck and hands turn grey). The letter to Osen, the chest of Raizo, the burnt field in the Vale.
