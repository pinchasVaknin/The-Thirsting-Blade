"""Everyone who is made on the shared body. The body itself (skeleton, joints, proportions) is the same for all of them,
so every movement and every fix to one fits all. A person is a build, a face, hair and an outfit put on top of it.
To add a character: add an entry here, run make_human.py with its name, then a material line in ArtSetup and a MakePerson line in PrefabSetup."""

# Shared by everyone: it decides where the joints are.
SKELETON = dict(gender=1.0, proportions=.8, height=.55)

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
    # An old farmer: thin, sunburnt, grey hair combed back, narrow trousers cut above the ankle for the field.
    "Farmer": dict(
        build=dict(age=.98, muscle=.42, weight=.34, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"head-oval": .5, "head-age-incr": 1.0, "neck-double-incr": .3, "l-cheek-volume-decr": .7, "r-cheek-volume-decr": .7, "l-cheek-bones-incr": .6, "r-cheek-bones-incr": .6, "l-eye-bag-incr": .9, "r-eye-bag-incr": .9,
              "l-eye-height2-decr": .3, "r-eye-height2-decr": .3, "eyebrows-angle-up": .45, "mouth-angles-up": .55, "mouth-laugh-lines-in": .9, "mouth-upperlip-volume-decr": .5, "mouth-lowerlip-volume-decr": .4,
              "nose-width2-incr": .4, "nose-volume-incr": .3, "chin-width-decr": .3, "forehead-scale-vert-incr": .35},
        skin="old_asian_male", hair="short04", brows="eyebrow009", hair_tint=(2.7, 2.6, 2.5), skin_tint=(.80, .80, .78), outfit=dict(cuff=.94, sleeve=.50, hem=.075, flare=.45)),

    # A young weaver: slight, a soft face, dark hair tied back.
    "Weaver": dict(
        build=dict(gender=0.0, age=.46, muscle=.42, weight=.44, race=dict(asian=.95, caucasian=.05, african=0.0)),
        face={"head-oval": .6, "chin-triangle": .35, "chin-width-decr": .4, "forehead-scale-vert-decr": .6, "mouth-angles-up": .45, "mouth-scale-horiz-decr": .2, "nose-scale-vert-decr": .2, "nose-point-up": .2,
              "l-eye-scale-incr": .3, "r-eye-scale-incr": .3, "eyebrows-trans-up": .2, "eyebrows-angle-up": .3, "neck-scale-horiz-decr": .4},
        skin="young_asian_female", hair="ponytail01", brows="eyebrow001", hair_tint=(.24, .19, .16), skin_tint=(.92, .84, .77), outfit=dict(cuff=1.06, sleeve=.62, hem=.015, flare=.62)),
}
