"""Everyone who is made on the shared body. The body itself (skeleton, joints, proportions) is the same for all of them,
so every movement and every fix to one fits all. A person is a build, a face, hair and an outfit put on top of it.
To add a character: add an entry here, run make_human.py with its name, then a material line in ArtSetup and a MakePerson line in PrefabSetup."""

# Shared by everyone: it decides where the joints are.
SKELETON = dict(gender=1.0, proportions=.8, height=.55)
# Also shared: the muscles that make a shoulder of an arm and a chest. Without them an arm sits on the trunk like a stick. A person has "flesh" times as much of it (1; women .3).
FLESH = {"torso-muscle-dorsi-incr": .7, "torso-muscle-pectoral-incr": .55, **{side + part: x for side in "lr" for part, x in (("-upperarm-shoulder-muscle-incr", .5), ("-upperarm-muscle-incr", .5), ("-lowerarm-muscle-incr", .35))}}

# Outfit: cuff = how far down the forearm the sleeve reaches (0..1), hem = height of the trouser hem above the ankle, flare = width of the trousers, hat = a straw hat.
PEOPLE = {
    # The bare body in a plain undersuit: the reference for joints and movement.
    "Body": dict(build=dict(age=.5, muscle=.65, weight=.5, race=dict(asian=.34, caucasian=.33, african=.33)), face={}, skin="young_asian_male", hair=None, brows="eyebrow001", outfit=None),

    "Samurai": dict(
        build=dict(age=.62, muscle=.78, weight=.50, race=dict(asian=.8, caucasian=.2, african=0.0)),
        face={"head-square": .35, "chin-width-incr": .35, "chin-prominent-incr": .3, "chin-jaw-drop-incr": .2, "eyebrows-trans-forward": .35, "eyebrows-trans-down": .45,
              "eyebrows-angle-down": .5, "mouth-angles-down": .25, "mouth-upperlip-volume-decr": .5, "mouth-lowerlip-volume-decr": .4, "nose-hump-incr": .25, "nose-scale-vert-incr": .2,
              "l-cheek-bones-incr": .5, "r-cheek-bones-incr": .5, "l-cheek-volume-decr": .35, "r-cheek-volume-decr": .35, "l-eye-height2-decr": .35, "r-eye-height2-decr": .35,
              "neck-scale-horiz-incr": .3, "neck-scale-vert-incr": .35},
        skin="middleage_asian_male", hair="ponytail01", brows="eyebrow012", outfit=dict(cuff=1.10, sleeve=.48, hem=.015, flare=1.0)),

    # A masterless wanderer: older, heavier, grey, with a straw hat, short sleeves and narrow trousers cut above the ankle.
    "Wanderer": dict(
        build=dict(age=.78, muscle=.70, weight=.58, race=dict(asian=.85, caucasian=.15, african=0.0)),
        face={"head-square": .5, "chin-width-incr": .6, "chin-jaw-drop-incr": .3, "eyebrows-trans-down": .55, "eyebrows-angle-down": .35, "mouth-angles-down": .5,
              "nose-scale-vert-incr": .1, "l-cheek-bones-incr": .25, "r-cheek-bones-incr": .25, "l-eye-height2-decr": .45, "r-eye-height2-decr": .45, "neck-scale-horiz-incr": .3},
        skin="old_asian_male", hair="ponytail01", brows="eyebrow009", hair_tint=(.62, .60, .58), skin_tint=(.93, .93, .93),
        outfit=dict(cuff=.92, sleeve=.58, hem=.075, flare=.45, hat=True)),

    # ---- people of the village ----
    # Ears sit a little high and the neck is not short: make_human.py takes away the skin under the collar, and a low earlobe would go with it.
    # An old farmer: thin, sunburnt, grey hair combed back, narrow trousers cut above the ankle for the field.
    "Farmer": dict(
        build=dict(age=.98, muscle=.42, weight=.34, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .6, "r-ear-lobe-decr": .6, "head-oval": .5, "head-age-incr": 1.0, "neck-double-incr": .3, "l-cheek-volume-decr": .7, "r-cheek-volume-decr": .7, "l-cheek-bones-incr": .6, "r-cheek-bones-incr": .6, "l-eye-bag-incr": .9, "r-eye-bag-incr": .9,
              "l-eye-height2-decr": .3, "r-eye-height2-decr": .3, "eyebrows-angle-up": .45, "mouth-angles-up": .55, "mouth-laugh-lines-in": .9, "mouth-upperlip-volume-decr": .5, "mouth-lowerlip-volume-decr": .4,
              "nose-width2-incr": .4, "nose-volume-incr": .3, "chin-width-decr": .3, "forehead-scale-vert-incr": .35},
        skin="old_asian_male", hair="short04", brows="eyebrow009", hair_tint=(2.7, 2.6, 2.5), skin_tint=(.88, .89, .86), outfit=dict(cuff=.94, sleeve=.50, hem=.075, flare=.45)),

    # A young weaver: slight, a soft face, dark hair tied back.
    "Weaver": dict(
        build=dict(gender=0.0, age=.46, muscle=.42, weight=.44, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .6, "r-ear-lobe-decr": .6, "head-oval": .6, "chin-triangle": .35, "chin-width-decr": .4, "forehead-scale-vert-decr": .6, "mouth-angles-up": .45, "mouth-scale-horiz-decr": .2, "nose-scale-vert-decr": .2, "nose-point-up": .2,
              "l-eye-scale-incr": .3, "r-eye-scale-incr": .3, "eyebrows-trans-up": .2, "eyebrows-angle-up": .3},
        skin="young_asian_female", hair="ponytail01", brows="eyebrow001", hair_tint=(.24, .19, .16), skin_tint=(.88, .77, .68), outfit=dict(cuff=1.06, sleeve=.62, hem=.015, flare=.62)),

    # A well-fed merchant: round face and belly, tidy dark hair, full sleeves and wide trousers down to the foot. Seen from close up before his shop.
    "Merchant": dict(
        build=dict(age=.70, muscle=.42, weight=1.0, race=dict(asian=.92, caucasian=.08, african=0.0)),
        face={"neck-scale-vert-incr": .45, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-round": .7, "head-fat-incr": .4, "neck-double-incr": .35, "stomach-pregnant-incr": .6, "l-cheek-volume-incr": .5, "r-cheek-volume-incr": .5,
              "chin-width-incr": .25, "mouth-angles-up": .8, "mouth-scale-horiz-incr": .35, "mouth-laugh-lines-in": .7, "forehead-temple-decr": .3, "l-cheek-bones-decr": .4, "r-cheek-bones-decr": .4, "nose-width2-incr": .4, "nose-volume-incr": .35, "l-eye-height2-decr": .25, "r-eye-height2-decr": .25, "eyebrows-angle-up": .5, "eyebrows-trans-up": .6},
        skin="middleage_asian_male", hair="short04", brows="eyebrow001", hair_tint=(.24, .22, .215), skin_tint=(.90, .81, .73), outfit=dict(cuff=1.08, sleeve=.62, hem=.015, flare=.85)),

    # A boy of eight. The joints are those of everyone, so a child is made of proportions: MakeHuman's age and a small "height" give the soft body and,
    # with the three head scales, a head a good third larger than a man's; longer thighs then bring hips and knees back to the shared joints.
    # "head-trans-up" and the small chin keep the cheeks above the collar, where make_human.py takes the skin away. His prefab is about .69 as large.
    "Boy": dict(
        build=dict(age=.19, muscle=.42, weight=.52, height=.34, race=dict(asian=.95, caucasian=.05, african=0.0)), flesh=0,
        face={"head-scale-horiz-incr": .85, "head-scale-vert-incr": .50, "head-scale-depth-incr": .85, "head-trans-up": .8, "upperlegs-height-incr": .45, "head-invertedtriangular": .4, "head-age-decr": .6,
              "chin-height-decr": .35, "chin-jaw-drop-decr": .4, "chin-width-decr": .5, "l-cheek-volume-incr": .5, "r-cheek-volume-incr": .5, "nose-scale-vert-decr": .3, "nose-volume-decr": .4, "nose-point-up": .3, "nose-hump-decr": .5, "mouth-scale-horiz-decr": .2, "mouth-angles-up": .7,
              "l-eye-scale-incr": .5, "r-eye-scale-incr": .5, "l-eye-trans-down": .2, "r-eye-trans-down": .2, "eyebrows-trans-up": .3, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .6, "r-ear-lobe-decr": .6},
        skin="young_asian_female", hair="short02", brows="eyebrow001", hair_tint=(.24, .20, .18), skin_tint=(.92, .81, .71), outfit=dict(cuff=1.02, sleeve=.50, hem=.19, flare=.50)),

    # The smith: broad and strong, a square face darkened by the fire, short hair, narrow clothes that keep clear of the sparks.
    "Smith": dict(
        build=dict(age=.60, muscle=.95, weight=.68, race=dict(asian=.95, caucasian=.05, african=0.0)), flesh=1.4,
        face={"neck-scale-vert-incr": .35, "neck-scale-horiz-incr": .45, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .6, "r-ear-lobe-decr": .6, "head-square": .75, "chin-width-incr": .7, "chin-prominent-incr": .35, "l-cheek-bones-incr": .4, "r-cheek-bones-incr": .4,
              "eyebrows-trans-down": .3, "eyebrows-trans-forward": .4, "nose-width2-incr": .5, "nose-hump-incr": .35, "nose-volume-incr": .3, "mouth-scale-horiz-incr": .3, "l-eye-height2-decr": .3, "r-eye-height2-decr": .3},
        skin="middleage_asian_male", hair="short01", brows="eyebrow012", hair_tint=(.17, .16, .16), skin_tint=(.76, .66, .59), outfit=dict(cuff=.92, sleeve=.50, hem=.06, flare=.45)),

    # A grandmother: small and slight, a soft lined face, grey hair tied back.
    "Grandmother": dict(
        build=dict(gender=0.0, age=.97, muscle=.35, weight=.42, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"neck-scale-vert-incr": .4, "neck-scale-horiz-incr": .6, "neck-scale-depth-incr": .3, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .6, "r-ear-lobe-decr": .6, "head-round": .5, "hip-scale-horiz-decr": 1.0, "measure-hips-circ-decr": .8, "head-age-incr": .9, "l-eye-bag-incr": .7, "r-eye-bag-incr": .7, "l-eye-height2-decr": .35, "r-eye-height2-decr": .35, "eyebrows-angle-up": .5,
              "mouth-angles-up": .5, "mouth-laugh-lines-in": .8, "mouth-upperlip-volume-decr": .4, "mouth-scale-horiz-decr": .2, "nose-width2-incr": .25, "chin-width-decr": .2},
        skin="old_asian_female", hair="ponytail01", brows="eyebrow006", hair_tint=(1.25, 1.22, 1.2), skin_tint=(.93, .88, .82), outfit=dict(cuff=1.02, sleeve=.56, hem=.03, flare=.55)),

    # ---- the cedar forest ----
    # The charcoal burner: sixty, lean and tough, a long bony face the smoke has darkened, grey hair cropped short.
    "Burner": dict(
        build=dict(age=.88, muscle=.62, weight=.36, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"neck-scale-vert-incr": .35, "neck-scale-horiz-incr": .25, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .6, "r-ear-lobe-decr": .6, "head-rectangular": .65, "head-age-incr": .75, "l-cheek-volume-decr": .8, "r-cheek-volume-decr": .8, "l-cheek-bones-incr": .7, "r-cheek-bones-incr": .7,
              "chin-height-incr": .35, "chin-prominent-incr": .3, "eyebrows-trans-down": .25, "eyebrows-trans-forward": .3, "l-eye-bag-incr": .7, "r-eye-bag-incr": .7, "l-eye-height2-decr": .4, "r-eye-height2-decr": .4, "nose-hump-incr": .5, "nose-scale-vert-incr": .25, "nose-width2-incr": .2, "mouth-laugh-lines-in": .7, "mouth-upperlip-volume-decr": .5, "mouth-lowerlip-volume-decr": .3},
        skin="old_asian_male", hair="short01", brows="eyebrow012", hair_tint=(1.5, 1.45, 1.4), skin_tint=(.74, .68, .62), outfit=dict(cuff=.92, sleeve=.50, hem=.07, flare=.45)),

    # Matahei the hunter: about fifty, sinewy, a narrow weathered face with high cheekbones and a hooked nose, dark hair tied back with grey in it.
    "Hunter": dict(
        build=dict(age=.72, muscle=.80, weight=.42, race=dict(asian=.95, caucasian=.05, african=0.0)), flesh=1.1,
        face={"neck-scale-vert-incr": .4, "neck-scale-horiz-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .6, "r-ear-lobe-decr": .6, "head-diamond": .55, "head-age-incr": .35, "l-cheek-bones-incr": .6, "r-cheek-bones-incr": .6, "l-cheek-volume-decr": .5, "r-cheek-volume-decr": .5,
              "chin-prominent-incr": .35, "chin-height-incr": .2, "eyebrows-trans-down": .35, "eyebrows-trans-forward": .35, "l-eye-height2-decr": .45, "r-eye-height2-decr": .45, "nose-hump-incr": .6, "nose-scale-vert-incr": .2, "mouth-laugh-lines-in": .5, "mouth-upperlip-volume-decr": .4},
        skin="middleage_asian_male", hair="ponytail01", brows="eyebrow012", hair_tint=(.42, .40, .39), skin_tint=(.78, .68, .59), outfit=dict(cuff=.92, sleeve=.50, hem=.07, flare=.45)),

    # ---- the village in the cedar forest ----
    # The headman: near seventy, broad and slow, a wide calm face, white hair cut short.
    "Headman": dict(
        build=dict(age=.93, muscle=.58, weight=.74, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"neck-scale-vert-incr": .4, "neck-scale-horiz-incr": .5, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-square": .55, "head-age-incr": .6, "neck-double-incr": .35, "chin-width-incr": .45, "l-cheek-volume-incr": 0.25, "r-cheek-volume-incr": 0.25, "l-eye-bag-incr": 0.6, "r-eye-bag-incr": 0.6, "l-eye-height2-decr": 0.45, "r-eye-height2-decr": 0.45, "eyebrows-angle-up": .25, "eyebrows-trans-forward": .4,
              "nose-width2-incr": .5, "nose-volume-incr": .45, "mouth-laugh-lines-in": .7, "mouth-upperlip-volume-decr": .5, "forehead-scale-vert-incr": .3},
        skin="old_asian_male", hair="short04", brows="eyebrow012", hair_tint=(2.9, 2.85, 2.8), skin_tint=(.86, .80, .73), outfit=dict(cuff=1.04, sleeve=.58, hem=.02, flare=.80)),

    # Okiku at the well, the mother of Nao: about forty, strong arms, a straight look, brown hair tied back.
    "WellWoman": dict(
        build=dict(gender=0.0, age=.66, muscle=.60, weight=.60, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-square": .35, "chin-width-incr": .25, "chin-prominent-incr": .2, "l-cheek-bones-incr": 0.6, "r-cheek-bones-incr": 0.6, "l-eye-height2-decr": 0.2, "r-eye-height2-decr": 0.2, "l-eye-bag-incr": 0.3, "r-eye-bag-incr": 0.3, "eyebrows-trans-down": .2, "nose-width2-incr": .3, "nose-hump-incr": .15, "mouth-scale-horiz-incr": .25, "mouth-angles-down": .15, "mouth-laugh-lines-in": .3},
        skin="middleage_asian_female", hair="ponytail01", brows="eyebrow006", hair_tint=(.34, .26, .21), skin_tint=(.86, .75, .65), outfit=dict(cuff=.96, sleeve=.52, hem=.04, flare=.58)),

    # Yasuke, who saws the boards: thirty, long and hard, a narrow jaw, hair full of dust.
    "Sawyer": dict(
        build=dict(age=.54, muscle=.92, weight=.44, race=dict(asian=.93, caucasian=.07, african=0.0)), flesh=1.35,
        face={"neck-scale-vert-incr": .45, "neck-scale-horiz-incr": .3, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-oval": .5, "chin-height-incr": .35, "chin-width-decr": .15, "l-cheek-volume-decr": 0.5, "r-cheek-volume-decr": 0.5, "l-cheek-bones-incr": 0.35, "r-cheek-bones-incr": 0.35, "eyebrows-trans-up": .15, "nose-scale-vert-incr": .3, "nose-width2-incr": .15, "mouth-scale-horiz-incr": .35, "mouth-angles-up": .25, "mouth-lowerlip-volume-incr": .3},
        skin="young_asian_male", hair="short02", brows="eyebrow009", hair_tint=(.50, .40, .30), skin_tint=(.80, .69, .59), outfit=dict(cuff=.90, sleeve=.48, hem=.08, flare=.45)),

    # Kiyo, eighty-one and blind: tiny, sunken cheeks, white hair tied back. Her eyes: make_blind_eyes in make_eyelid_textures.py.
    "BlindWoman": dict(
        build=dict(gender=0.0, age=1.0, muscle=.28, weight=.30, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"neck-scale-vert-incr": .45, "neck-scale-depth-incr": .3, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-oval": .6, "hip-scale-horiz-decr": 1.0, "measure-hips-circ-decr": .8, "head-age-incr": 1.0, "l-cheek-volume-decr": 0.9, "r-cheek-volume-decr": 0.9, "l-cheek-bones-incr": 0.7, "r-cheek-bones-incr": 0.7, "l-eye-bag-incr": 0.8, "r-eye-bag-incr": 0.8, "l-eye-height2-decr": 0.55, "r-eye-height2-decr": 0.55, "eyebrows-angle-up": .7, "mouth-angles-up": .3, "mouth-laugh-lines-in": .9, "mouth-upperlip-volume-decr": .7, "mouth-lowerlip-volume-decr": .5,
              "chin-prominent-incr": .4, "nose-hump-incr": .35, "nose-scale-vert-incr": .2},
        skin="old_asian_female", hair="ponytail01", brows="eyebrow006", hair_tint=(2.6, 2.55, 2.5), skin_tint=(.96, .92, .87), outfit=dict(cuff=1.0, sleeve=.54, hem=.03, flare=.50)),

    # Nao, nine: made of proportions like the boy, a round face, hair tied back like that of her mother.
    "Girl": dict(
        build=dict(gender=0.0, age=.20, muscle=.40, weight=.48, height=.36, race=dict(asian=.95, caucasian=.05, african=0.0)), flesh=0,
        face={"head-scale-horiz-incr": .80, "head-scale-vert-incr": .46, "head-scale-depth-incr": .80, "head-trans-up": .8, "upperlegs-height-incr": .42, "head-round": .5, "head-age-decr": .6, "chin-height-decr": .35, "chin-jaw-drop-decr": .4, "chin-width-decr": .35, "l-cheek-volume-incr": 0.6, "r-cheek-volume-incr": 0.6, "l-eye-scale-incr": 0.55, "r-eye-scale-incr": 0.55, "l-eye-trans-down": 0.2, "r-eye-trans-down": 0.2, "l-ear-trans-up": 0.5, "r-ear-trans-up": 0.5, "l-ear-lobe-decr": 0.6, "r-ear-lobe-decr": 0.6, "nose-scale-vert-decr": .3, "nose-volume-decr": .4, "nose-point-up": .4, "nose-hump-decr": .5,
              "mouth-scale-horiz-decr": .3, "mouth-angles-up": .4, "eyebrows-trans-up": .35, "eyebrows-angle-up": .3},
        skin="young_asian_female", hair="ponytail01", brows="eyebrow001", hair_tint=(.22, .18, .16), skin_tint=(.93, .83, .74), outfit=dict(cuff=1.02, sleeve=.52, hem=.16, flare=.52)),

    # Shinpachi, who rode with Raizo until a horse broke his leg: fifty, grizzled, a crooked nose, still built like a fighter.
    "OldRider": dict(
        build=dict(age=.78, muscle=.80, weight=.60, race=dict(asian=.90, caucasian=.10, african=0.0)), flesh=1.15,
        face={"neck-scale-vert-incr": .35, "neck-scale-horiz-incr": .5, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-rectangular": .4, "head-square": .3, "chin-width-incr": .4, "chin-jaw-drop-incr": .25, "l-cheek-bones-incr": 0.7, "r-cheek-bones-incr": 0.7, "l-cheek-volume-decr": 0.4, "r-cheek-volume-decr": 0.4, "l-eye-bag-incr": 0.7, "r-eye-bag-incr": 0.7, "l-eye-height2-decr": 0.35, "r-eye-height2-decr": 0.35, "nose-hump-incr": .8, "nose-width2-incr": .35, "eyebrows-trans-down": .3, "eyebrows-trans-forward": .5, "mouth-angles-up": .35, "mouth-laugh-lines-in": .8, "mouth-scale-horiz-incr": .3},
        skin="middleage_asian_male", hair="ponytail01", brows="eyebrow012", hair_tint=(1.15, 1.10, 1.05), skin_tint=(.78, .69, .61), outfit=dict(cuff=.98, sleeve=.54, hem=.04, flare=.62)),

    # ---- the night at the gate ----
    # Ren at fourteen: the bones of the face he will have, still soft. Like the boy he is made of proportions; his prefab is about .88 as large.
    "YoungRen": dict(
        build=dict(age=.31, muscle=.50, weight=.44, height=.46, race=dict(asian=.8, caucasian=.2, african=0.0)), flesh=.35,
        face={"head-scale-horiz-incr": .28, "head-scale-vert-incr": .16, "head-scale-depth-incr": .28, "head-trans-up": .3, "neck-scale-vert-incr": .3, "head-square": .1, "chin-width-incr": .1, "eyebrows-trans-down": .15, "eyebrows-angle-down": .2, "nose-hump-incr": .1, "nose-scale-vert-incr": .05,
              "l-cheek-bones-incr": .25, "r-cheek-bones-incr": .25, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .6, "r-ear-lobe-decr": .6, "l-eye-scale-incr": .2, "r-eye-scale-incr": .2},
        skin="young_asian_male", hair="ponytail01", brows="eyebrow001", skin_tint=(.96, .90, .85), outfit=dict(cuff=1.02, sleeve=.48, hem=.03, flare=.80)),

    # Master Shigen: old and lean, white hair tied back, a face at rest. Nothing on him says what he was.
    "Shigen": dict(
        build=dict(age=.95, muscle=.62, weight=.38, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-rectangular": .5, "head-age-incr": .7, "l-cheek-volume-decr": .6, "r-cheek-volume-decr": .6, "l-cheek-bones-incr": .7, "r-cheek-bones-incr": .7, "nose-hump-incr": .4, "nose-scale-vert-incr": .3,
              "chin-prominent-incr": .3, "forehead-scale-vert-incr": .3, "l-eye-height2-decr": .4, "r-eye-height2-decr": .4, "eyebrows-angle-up": .2, "mouth-upperlip-volume-decr": .5, "mouth-lowerlip-volume-decr": .4},
        skin="old_asian_male", hair="ponytail01", brows="eyebrow009", hair_tint=(2.7, 2.65, 2.6), skin_tint=(.95, .93, .90), outfit=dict(cuff=1.08, sleeve=.60, hem=.015, flare=.95)),

    # ---- the band on the road ----
    # The one who strikes first: lean and young, a narrow face, hair cut with a knife.
    "BanditYoung": dict(
        build=dict(age=.50, muscle=.62, weight=.36, race=dict(asian=.92, caucasian=.08, african=0.0)),
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-invertedtriangular": .5, "l-cheek-volume-decr": .7, "r-cheek-volume-decr": .7, "l-cheek-bones-incr": .5, "r-cheek-bones-incr": .5, "chin-width-decr": .3, "chin-prominent-incr": .2,
              "nose-hump-incr": .5, "nose-scale-vert-incr": .2, "eyebrows-angle-down": .6, "eyebrows-trans-down": .3, "mouth-angles-down": .3, "mouth-scale-horiz-incr": .25, "l-eye-height2-decr": .3, "r-eye-height2-decr": .3},
        skin="young_asian_male", hair="short02", brows="eyebrow001", hair_tint=(.26, .22, .20), skin_tint=(.86, .76, .68), outfit=dict(cuff=.90, sleeve=.50, hem=.075, flare=.45)),

    # The one who waits: past forty, thick in the neck and the belly, a flat broken nose.
    "BanditOld": dict(
        build=dict(age=.74, muscle=.72, weight=.82, race=dict(asian=.92, caucasian=.08, african=0.0)), flesh=1.2,
        face={"neck-scale-vert-incr": .35, "neck-scale-horiz-incr": .6, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-square": .7, "head-fat-incr": .2, "chin-width-incr": .7, "chin-jaw-drop-incr": .2, "nose-width2-incr": .7, "nose-volume-incr": .4, "nose-hump-decr": .4,
              "l-eye-bag-incr": .7, "r-eye-bag-incr": .7, "l-eye-height2-decr": .5, "r-eye-height2-decr": .5, "eyebrows-trans-down": .5, "eyebrows-trans-forward": .5, "mouth-angles-down": .5, "mouth-laugh-lines-in": .4},
        skin="middleage_asian_male", hair="short04", brows="eyebrow012", hair_tint=(.42, .39, .37), skin_tint=(.80, .71, .64), outfit=dict(cuff=.92, sleeve=.54, hem=.06, flare=.55)),

    # Their leader: strong and straight, hard cheekbones, greying hair tied back. He would rather shoot than fight.
    "BanditBoss": dict(
        build=dict(age=.70, muscle=.90, weight=.52, race=dict(asian=.88, caucasian=.12, african=0.0)), flesh=1.3,
        face={"neck-scale-vert-incr": .40, "neck-scale-horiz-incr": .4, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-rectangular": .6, "chin-width-incr": .5, "chin-prominent-incr": .5, "l-cheek-bones-incr": .9, "r-cheek-bones-incr": .9, "l-cheek-volume-decr": .6, "r-cheek-volume-decr": .6,
              "nose-hump-incr": .6, "nose-scale-vert-incr": .3, "l-eye-height2-decr": .55, "r-eye-height2-decr": .55, "eyebrows-trans-down": .55, "eyebrows-angle-down": .55, "eyebrows-trans-forward": .5, "mouth-angles-down": .5, "mouth-upperlip-volume-decr": .5},
        skin="middleage_asian_male", hair="ponytail01", brows="eyebrow012", hair_tint=(.80, .77, .74), skin_tint=(.84, .75, .67), outfit=dict(cuff=1.0, sleeve=.54, hem=.03, flare=.80)),

    # ---- the toll gate ----
    # He takes the money and has seen everybody: near sixty, a long sad face, heavy lids.
    "GuardOld": dict(
        build=dict(age=.84, muscle=.55, weight=.60, race=dict(asian=.92, caucasian=.08, african=0.0)),
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .3, "r-ear-lobe-decr": .3, "head-rectangular": .7, "head-age-incr": .4, "chin-height-incr": .4, "l-eye-bag-incr": .9, "r-eye-bag-incr": .9, "l-eye-height2-decr": .6, "r-eye-height2-decr": .6,
              "eyebrows-angle-up": .4, "nose-scale-vert-incr": .4, "nose-width2-incr": .3, "mouth-angles-down": .7, "mouth-laugh-lines-in": .6, "mouth-lowerlip-volume-decr": .2},
        skin="old_asian_male", hair="short04", brows="eyebrow009", hair_tint=(1.25, 1.2, 1.15), skin_tint=(.86, .79, .72), outfit=dict(cuff=.98, sleeve=.52, hem=.05, flare=.55)),

    # He stands beside him and hopes that somebody will not pay: broad, hardly twenty-five, a round face that wants to look hard.
    "GuardYoung": dict(
        build=dict(age=.54, muscle=.82, weight=.60, race=dict(asian=.92, caucasian=.08, african=0.0)), flesh=1.15,
        face={"neck-scale-vert-incr": .3, "neck-scale-horiz-incr": .4, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-round": .5, "head-square": .2, "chin-jaw-drop-incr": .3, "nose-width2-incr": .4, "nose-volume-incr": .2,
              "eyebrows-trans-down": .6, "eyebrows-angle-down": .5, "l-eye-height2-decr": .35, "r-eye-height2-decr": .35, "mouth-angles-down": .3, "mouth-upperlip-volume-incr": .2},
        skin="young_asian_male", hair="ponytail01", brows="eyebrow012", hair_tint=(.30, .26, .24), skin_tint=(.90, .80, .72), outfit=dict(cuff=.94, sleeve=.52, hem=.06, flare=.55)),

    # ---- the camp of the bandits ----
    # He keeps the fire and the pot: past fifty, heavy, the round face of somebody who was a cook before.
    "CampCook": dict(
        build=dict(age=.79, muscle=.60, weight=.90, race=dict(asian=.92, caucasian=.08, african=0.0)), flesh=1.1,
        face={"neck-scale-vert-incr": .25, "neck-scale-horiz-incr": .7, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .2, "r-ear-lobe-decr": .2, "head-round": .7, "head-fat-incr": .5, "chin-jaw-drop-incr": .6, "nose-width2-incr": .6, "nose-volume-incr": .5,
              "l-cheek-volume-incr": .5, "r-cheek-volume-incr": .5, "l-eye-bag-incr": .5, "r-eye-bag-incr": .5, "l-eye-height2-decr": .5, "r-eye-height2-decr": .5, "eyebrows-angle-up": .3, "mouth-laugh-lines-in": .5, "mouth-lowerlip-volume-incr": .3},
        skin="middleage_asian_male", hair="short02", brows="eyebrow009", hair_tint=(.62, .59, .56), skin_tint=(.84, .72, .64), outfit=dict(cuff=.90, sleeve=.54, hem=.06, flare=.50)),

    # He goes his round and is bored: long and bony, thirty, a crooked nose and a hard mouth.
    "CampGuard": dict(
        build=dict(age=.60, muscle=.70, weight=.40, race=dict(asian=.92, caucasian=.08, african=0.0)), flesh=1.1,
        face={"neck-scale-vert-incr": .55, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-rectangular": .8, "chin-height-incr": .5, "chin-prominent-incr": .4, "l-cheek-bones-incr": .7, "r-cheek-bones-incr": .7, "l-cheek-volume-decr": .6, "r-cheek-volume-decr": .6,
              "nose-hump-incr": .8, "nose-scale-vert-incr": .4, "l-eye-height2-decr": .4, "r-eye-height2-decr": .4, "eyebrows-trans-down": .5, "eyebrows-angle-down": .3, "mouth-scale-horiz-incr": .3, "mouth-upperlip-volume-decr": .5},
        skin="middleage_asian_male", hair="ponytail01", brows="eyebrow012", hair_tint=(.34, .30, .28), skin_tint=(.80, .69, .60), outfit=dict(cuff=.94, sleeve=.50, hem=.05, flare=.50)),

    # The archer on the watch post: twenty-five, quiet, narrow eyes used to looking far.
    "CampArcher": dict(
        build=dict(age=.53, muscle=.72, weight=.44, race=dict(asian=.95, caucasian=.05, african=0.0)), flesh=1.15,
        face={"neck-scale-vert-incr": .40, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-oval": .5, "l-cheek-bones-incr": .6, "r-cheek-bones-incr": .6, "chin-width-decr": .2, "nose-scale-vert-incr": .2, "nose-hump-incr": .3,
              "l-eye-height2-decr": .65, "r-eye-height2-decr": .65, "eyebrows-trans-down": .4, "eyebrows-angle-down": .25, "mouth-angles-down": .2, "mouth-upperlip-volume-decr": .2},
        skin="young_asian_male", hair="ponytail01", brows="eyebrow001", hair_tint=(.24, .21, .20), skin_tint=(.87, .77, .69), outfit=dict(cuff=.92, sleeve=.50, hem=.04, flare=.60)),

    # Daikichi, the son of the farmer and the father of the boy: thirty-four, thin like the one, the wide eyes and short nose of the other, tired, badly shaven hair tied back.
    "Daikichi": dict(
        build=dict(age=.64, muscle=.60, weight=.38, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"neck-scale-vert-incr": .40, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .6, "r-ear-lobe-decr": .6, "head-oval": .5, "l-cheek-volume-decr": .5, "r-cheek-volume-decr": .5, "l-cheek-bones-incr": .5, "r-cheek-bones-incr": .5, "l-eye-bag-incr": .8, "r-eye-bag-incr": .8,
              "l-eye-scale-incr": .25, "r-eye-scale-incr": .25, "eyebrows-angle-up": .6, "eyebrows-trans-down": .15, "mouth-angles-down": .30, "mouth-laugh-lines-in": .35, "mouth-upperlip-volume-decr": .3, "nose-width2-incr": .4, "nose-volume-incr": .15, "nose-scale-vert-decr": .15, "chin-width-decr": .35, "forehead-scale-vert-incr": .25},
        skin="middleage_asian_male", hair="short04", brows="eyebrow009", hair_tint=(.30, .26, .24), skin_tint=(.87, .80, .73), outfit=dict(cuff=.94, sleeve=.50, hem=.06, flare=.50)),

    # ---- the fort of Raizo ----
    # He has the gate: forty-five, a soldier once, upright, a hard jaw and deep lines; he says a thing once.
    "FortSergeant": dict(
        build=dict(age=.72, muscle=.84, weight=.54, race=dict(asian=.93, caucasian=.07, african=0.0)), flesh=1.2,
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "neck-scale-horiz-incr": .4, "head-square": .6, "chin-width-incr": .4, "chin-prominent-incr": .5, "l-cheek-bones-incr": .6, "r-cheek-bones-incr": .6, "nose-scale-vert-incr": .35, "nose-hump-incr": .2, "eyebrows-trans-down": .5, "eyebrows-angle-down": .3, "l-eye-height2-decr": .4, "r-eye-height2-decr": .4, "mouth-laugh-lines-in": .7, "mouth-angles-down": .5, "mouth-upperlip-volume-decr": .5},
        skin="middleage_asian_male", hair="short04", brows="eyebrow012", hair_tint=(0.85, 0.82, 0.79), skin_tint=(0.8, 0.7, 0.62), outfit=dict(cuff=1.0, sleeve=.52, hem=.03, flare=.62)),

    # The long one beside him: twenty-eight, a narrow head on a long neck, ears that stand off, a mouth that is never quite shut.
    "FortLong": dict(
        build=dict(age=.55, muscle=.66, weight=.38, race=dict(asian=.93, caucasian=.07, african=0.0)), flesh=1.05,
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-oval": .7, "chin-height-incr": .5, "chin-width-decr": .3, "l-cheek-volume-decr": .5, "r-cheek-volume-decr": .5, "nose-scale-vert-incr": .5, "nose-width2-decr": .2, "eyebrows-angle-up": .2, "eyebrows-trans-up": .2, "mouth-lowerlip-volume-incr": .4, "l-ear-scale-incr": .5, "r-ear-scale-incr": .5},
        skin="young_asian_male", hair="short02", brows="eyebrow001", hair_tint=(0.28, 0.24, 0.22), skin_tint=(0.86, 0.76, 0.67), outfit=dict(cuff=.92, sleeve=.50, hem=.06, flare=.50)),

    # The one with the iron club: thirty-five, as broad as a door, a small nose in a big flat face.
    "FortHeavy": dict(
        build=dict(age=.65, muscle=.95, weight=.86, race=dict(asian=.93, caucasian=.07, african=0.0)), flesh=1.35,
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "neck-scale-horiz-incr": .8, "head-square": .5, "head-round": .4, "head-fat-incr": .3, "chin-width-incr": .7, "chin-jaw-drop-incr": .3, "nose-scale-vert-decr": .3, "nose-width2-incr": .5, "l-cheek-volume-incr": .4, "r-cheek-volume-incr": .4, "l-eye-height2-decr": .55, "r-eye-height2-decr": .55, "eyebrows-trans-down": .4, "mouth-scale-horiz-incr": .3, "mouth-angles-down": .2},
        skin="middleage_asian_male", hair="ponytail01", brows="eyebrow012", hair_tint=(0.26, 0.23, 0.21), skin_tint=(0.83, 0.71, 0.61), outfit=dict(cuff=.90, sleeve=.56, hem=.06, flare=.60)),

    # Otsuru, who pours for them: past fifty, strong and quick, a wide mouth, grey in her hair.
    "FortKeeper": dict(
        build=dict(gender=0.0, age=.78, muscle=.55, weight=.66, race=dict(asian=.93, caucasian=.07, african=0.0)),
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-round": .4, "head-square": .2, "chin-prominent-incr": .3, "l-cheek-bones-incr": .7, "r-cheek-bones-incr": .7, "mouth-scale-horiz-incr": .4, "mouth-laugh-lines-in": .7, "mouth-angles-up": .3, "eyebrows-angle-up": .2, "l-eye-bag-incr": .4, "r-eye-bag-incr": .4, "nose-width2-incr": .3},
        skin="middleage_asian_female", hair="ponytail01", brows="eyebrow006", hair_tint=(0.95, 0.9, 0.86), skin_tint=(0.86, 0.75, 0.66), outfit=dict(cuff=.94, sleeve=.52, hem=.04, flare=.58)),

    # Kyuzo with the horses: sixty-five, small and bow-legged, a face like an old boot, white stubble on the head.
    "FortGroom": dict(
        build=dict(age=.90, muscle=.58, weight=.36, race=dict(asian=.93, caucasian=.07, african=0.0)),
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-invertedtriangular": .4, "head-age-incr": .8, "l-cheek-volume-decr": .7, "r-cheek-volume-decr": .7, "l-cheek-bones-incr": .6, "r-cheek-bones-incr": .6, "chin-prominent-incr": .5, "nose-hump-incr": .3, "nose-volume-incr": .4, "mouth-laugh-lines-in": .9, "mouth-angles-up": .4, "mouth-upperlip-volume-decr": .5, "l-eye-height2-decr": .4, "r-eye-height2-decr": .4},
        skin="old_asian_male", hair="short04", brows="eyebrow009", hair_tint=(2.3, 2.25, 2.2), skin_tint=(0.8, 0.7, 0.61), outfit=dict(cuff=.90, sleeve=.50, hem=.09, flare=.42)),

    # Senta, who plays and loses: thirty, a soft handsome face, hair tied back with care.
    "FortGambler": dict(
        build=dict(age=.58, muscle=.55, weight=.50, race=dict(asian=.93, caucasian=.07, african=0.0)),
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-oval": .6, "chin-width-decr": .2, "nose-scale-vert-incr": .2, "eyebrows-trans-up": .3, "eyebrows-angle-up": .3, "mouth-angles-up": .5, "mouth-scale-horiz-incr": .2, "l-eye-scale-incr": .15, "r-eye-scale-incr": .15, "mouth-lowerlip-volume-incr": .2},
        skin="young_asian_male", hair="ponytail01", brows="eyebrow001", hair_tint=(0.22, 0.19, 0.18), skin_tint=(0.93, 0.83, 0.75), outfit=dict(cuff=1.0, sleeve=.54, hem=.03, flare=.66)),

    # Gonta, who has eaten and drunk too much for twenty years: fifty, heavy, a red broken nose, thin grey hair.
    "FortDrinker": dict(
        build=dict(age=.80, muscle=.55, weight=.92, race=dict(asian=.93, caucasian=.07, african=0.0)), flesh=1.1,
        face={"neck-scale-vert-incr": .35, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "neck-scale-horiz-incr": .7, "head-fat-incr": .6, "head-rectangular": .3, "chin-jaw-drop-incr": .5, "nose-volume-incr": .6, "nose-width2-incr": .5, "nose-hump-incr": .4, "l-eye-bag-incr": .9, "r-eye-bag-incr": .9, "l-eye-height2-decr": .6, "r-eye-height2-decr": .6, "eyebrows-angle-up": .5, "mouth-lowerlip-volume-incr": .4, "mouth-laugh-lines-in": .6},
        skin="old_asian_male", hair="short01", brows="eyebrow009", hair_tint=(1.5, 1.45, 1.4), skin_tint=(0.9, 0.68, 0.58), outfit=dict(cuff=.90, sleeve=.56, hem=.06, flare=.52)),
    # Bunji, who wins: forty, lean, a long still face, eyes that count; he shaves every morning.
    "FortWinner": dict(
        build=dict(age=.68, muscle=.60, weight=.40, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"neck-scale-vert-incr": .40, "l-ear-trans-up": .5, "r-ear-trans-up": .5, "l-ear-lobe-decr": .5, "r-ear-lobe-decr": .5, "head-rectangular": .6, "chin-height-incr": .3, "l-cheek-bones-incr": .7, "r-cheek-bones-incr": .7, "l-cheek-volume-decr": .5, "r-cheek-volume-decr": .5, "nose-scale-vert-incr": .3, "nose-width2-decr": .2,
              "l-eye-height2-decr": .6, "r-eye-height2-decr": .6, "eyebrows-trans-up": .2, "mouth-scale-horiz-decr": .2, "mouth-upperlip-volume-decr": .5, "mouth-lowerlip-volume-decr": .4},
        skin="middleage_asian_male", hair="ponytail01", brows="eyebrow001", hair_tint=(.50, .47, .45), skin_tint=(.89, .80, .72), outfit=dict(cuff=1.02, sleeve=.54, hem=.03, flare=.66)),
}
