using System.Windows.Media;
using CydLan.Core;
using Brushes = System.Windows.Media.Brushes;

namespace CydLan.Desktop;

/// <summary>Full visual and behavioral configuration for the floating desktop companion.</summary>
public sealed record PetAppearance(
    string Body,
    string Ears,
    string Eyes,
    string Mouth,
    string Cheeks,
    string Glasses,
    string Hat,
    string Outfit,
    string Back,
    string Prop,
    string Feet,
    string Pattern,
    string Vibe,
    string BodyColor,
    string AccentColor,
    string DetailColor,
    double Size,
    string Brows = "none",
    string Aura = "none",
    string Tail = "none",
    string Mark = "none",
    string Outline = "auto",
    string EyeColor = "",
    string Gesture = "none")
{
    public static PetAppearance Default { get; } = new(
        "squircle", "auto", "dot", "smile", "blush",
        "none", "auto", "auto", "none", "none",
        "paws", "solid", "bouncy", "", "", "", 1.0, "none", "none", "none", "none", "auto", "", "none");

    public static PetAppearance From(AppSettings s) => new(
        FloatingPetStyle.NormalizeBody(s.PetBody),
        FloatingPetStyle.NormalizeEars(s.PetEars),
        FloatingPetStyle.NormalizeEyes(s.PetEyes),
        FloatingPetStyle.NormalizeMouth(s.PetMouth),
        FloatingPetStyle.NormalizeCheeks(s.PetCheeks),
        FloatingPetStyle.NormalizeGlasses(s.PetGlasses),
        FloatingPetStyle.NormalizeHat(s.PetHat),
        FloatingPetStyle.NormalizeOutfit(s.PetOutfit),
        FloatingPetStyle.NormalizeBack(s.PetBack),
        FloatingPetStyle.NormalizeProp(s.PetProp),
        FloatingPetStyle.NormalizeFeet(s.PetFeet),
        FloatingPetStyle.NormalizePattern(s.PetPattern),
        FloatingPetStyle.NormalizeVibe(s.PetVibe),
        AppearanceOptions.NormalizeHex(s.PetBodyColor),
        AppearanceOptions.NormalizeHex(s.PetAccentColor),
        AppearanceOptions.NormalizeHex(s.PetDetailColor),
        FloatingPetStyle.ClampSize(s.PetSize),
        FloatingPetStyle.NormalizeBrows(s.PetBrows),
        FloatingPetStyle.NormalizeAura(s.PetAura),
        FloatingPetStyle.NormalizeTail(s.PetTail),
        FloatingPetStyle.NormalizeMark(s.PetMark),
        FloatingPetStyle.NormalizeOutline(s.PetOutline),
        AppearanceOptions.NormalizeHex(s.PetEyeColor),
        FloatingPetStyle.NormalizeGesture(s.PetGesture));

    public static PetAppearance? FromWireCode(string? petCode)
    {
        if (string.IsNullOrWhiteSpace(petCode)) return null;
        var temp = new AppSettings();
        return CompanionProfileCodec.TryDecodeInto(petCode, temp) ? From(temp) : null;
    }

    public string ToWireCode()
    {
        var temp = new AppSettings();
        FloatingPetStyle.Apply(this, temp);
        return CompanionProfileCodec.Encode(temp);
    }
}

public sealed record PetPreset(string Name, PetAppearance Appearance)
{
    public override string ToString() => Name;
}

/// <summary>Option catalogs, presets, normalization, and randomizer for companion customization.</summary>
public static class FloatingPetStyle
{
    public const string Auto = "auto";
    public const string None = "none";
    public const double MinSize = .75;
    public const double MaxSize = 5.0;
    /// <summary>Largest size drawn inside a fixed-size preview.</summary>
    public const double MaxInlineSize = 1.35;

    public static IReadOnlyList<StyleOption> Bodies { get; } =
    [
        new("squircle", "Squircle"),
        new("round", "Mochi"),
        new("bean", "Bean"),
        new("pear", "Pear"),
        new("star", "Star"),
        new("mecha", "Mecha"),
        new("cloud", "Cloud"),
        new("ghost", "Spirit"),
        new("heart", "Heart"),
        new("cube", "Voxel"),
        new("slime", "Slime"),
        new("egg", "Egg"),
        new("mushroom", "Mushroom"),
        new("octo", "Octo"),
        new("drop", "Droplet"),
        new("chonk", "Chonk"),
        new("catloaf", "Loaf"),
        new("gem", "Crystal"),
        new("flame", "Flame"),
        new("pudding", "Pudding"),
        new("onigiri", "Onigiri"),
        new("phantom", "Phantom"),
        new("capsule", "Gacha"),
        new("chibi", "Chibi"),
        new("acorn", "Acorn"),
        new("prism", "Prism"),
        new("dumpling", "Dumpling"),
        new("pillow", "Pillow"),
        new("lantern", "Lantern"),
        new("pancake", "Pancake"),
        new("pinecone", "Pinecone"),
        new("crescent", "Crescent"),
        new("toast", "Toast"),
        new("jellybean", "Jellybean"),
        new("snowball", "Snowball"),
        new("muffin", "Muffin"),
        new("boba", "Boba cup"),
        new("hexagon", "Hexagon"),
        new("crownbody", "Royal crown"),
        new("cactus", "Cactus"),
        new("teapotbody", "Teapot"),
        new("cloudpuff", "Fluff cloud"),
        new("bellbody", "Bell"),
        new("diamondbody", "Facet"),
        new("stegosaurus", "Stegosaurus"),
        new("trex", "T. Rex"),
        new("triceratops", "Triceratops"),
        new("brachiosaurus", "Brachiosaurus"),
        new("ankylosaurus", "Ankylosaurus"),
        new("spinosaurus", "Spinosaurus"),
        new("parasaurolophus", "Parasaurolophus"),
        new("carnotaurus", "Carnotaurus"),
        new("velociraptor", "Velociraptor")
    ];

    public static IReadOnlyList<StyleOption> Ears { get; } =
    [
        new(Auto, "Classic"),
        new("cat", "Cat"),
        new("bunny", "Bunny"),
        new("bear", "Bear"),
        new("fox", "Fox"),
        new("floppy", "Puppy"),
        new("elf", "Elf"),
        new("devil", "Horns"),
        new("antler", "Antlers"),
        new("mecha", "V-fin"),
        new("fin", "Axolotl"),
        new("mouse", "Mouse"),
        new("panda", "Panda"),
        new("unicorn", "Unicorn"),
        new("dragon", "Dragon"),
        new("sheep", "Sheep"),
        new("leaf", "Leaves"),
        new("wings", "Mini wings"),
        new("ram", "Ram horns"),
        new("frog", "Frog eyes"),
        new("bat", "Bat ears"),
        new("wolf", "Wolf"),
        new("plume", "Angel tuft"),
        new("radar", "Twin radar"),
        new("royal", "Royal horns"),
        new("shiba", "Shiba"),
        new("koala", "Koala"),
        new("lamb", "Lamb"),
        new("lupine", "Long wolf"),
        new("deer", "Fawn"),
        new("moth", "Moth antennae"),
        new("sealion", "Sea lion"),
        new("owl", "Owl tufts"),
        new("robotdish", "Receiver dishes"),
        new("petalears", "Petal ears"),
        new("lynx", "Lynx"),
        new("dragonhorns", "Curved horns"),
        new("sharkears", "Fin ears"),
        new("butterflyears", "Wing ears"),
        new("leafsprout", "Twin leaves"),
        new("crystale", "Crystal ears"),
        new("crownpoints", "Crown tips"),
        new("carnotaurhorns", "Carnotaurus horns"),
        new(None, "None")
    ];

    public static IReadOnlyList<StyleOption> Eyes { get; } =
    [
        new("dot", "Glossy"),
        new("big", "Kawaii"),
        new("cat", "Cat"),
        new("star", "Starry"),
        new("heart", "Heart"),
        new("sparkle", "Sparkle"),
        new("visor", "Visor"),
        new("chill", "Chill"),
        new("wink", "Wink"),
        new("sleepy", "Comfy"),
        new("spiral", "Dizzy"),
        new("button", "Plush"),
        new("anime", "Anime"),
        new("uwu", "UwU"),
        new("robot", "LED"),
        new("tiny", "Beady"),
        new("glow", "Glow"),
        new("cyber", "Cyber"),
        new("fire", "Blazing"),
        new("crescent", "Crescent"),
        new("diamond", "Diamond"),
        new("smug", "Smug"),
        new("cash", "Cash"),
        new("dizzy_x", "X_X"),
        new("hypno", "Hypno"),
        new("pixel", "Pixel"),
        new("happy_arc", "Happy ^^"),
        new("starburst", "Burst"),
        new("target", "Target"),
        new("tired", "Bags"),
        new("love_swirl", "Love swirl"),
        new("laser", "Laser"),
        new("teardrops", "Teardrop"),
        new("keyholes", "Keyhole"),
        new("plus", "Plus"),
        new("mooneye", "Moonlit"),
        new("daisyeye", "Daisy"),
        new("slit", "Gecko"),
        new("ringeye", "Ring"),
        new("checkeriris", "Checker"),
        new("wavyeye", "Wavy"),
        new("frosteye", "Snowflake"),
        new("heartspark", "Star-heart"),
        new("lightningeye", "Bolt eye"),
        new("spiralgalaxy", "Galaxy"),
        new("catwink", "Playful slit"),
        new("diamondiris", "Gem iris"),
        new("sleepyline", "Zen line")
    ];

    public static IReadOnlyList<StyleOption> Marks { get; } =
    [
        new(None, "None"),
        new("gem", "Gem"),
        new("star", "Star"),
        new("moon", "Moon"),
        new("thirdeye", "Third eye"),
        new("bolt", "Bolt"),
        new("heart", "Heart"),
        new("bandaid", "Band-aid"),
        new("rune", "Rune"),
        new("swirl", "Swirl"),
        new("crown", "Mini crown"),
        new("blossom", "Blossom"),
        new("stitch", "Stitch"),
        new("halodot", "Ring dot"),
        new("compass", "Compass"),
        new("leafmark", "Leaf"),
        new("pawmark", "Paw print"),
        new("raindrop", "Raindrop"),
        new("hourglass", "Hourglass"),
        new("snowmark", "Snow crystal"),
        new("planetmark", "Ringed planet"),
        new("musicmark", "Music note"),
        new("diamondpair", "Twin diamonds"),
        new("eyedot", "Third-eye dot")
    ];

    public static IReadOnlyList<StyleOption> Brows { get; } =
    [
        new(None, "Clean"),
        new("soft", "Arched"),
        new("happy", "Upbeat"),
        new("focused", "Fierce"),
        new("worried", "Puppy"),
        new("unibrow", "Unibrow"),
        new("thick", "Bold"),
        new("raised", "Skeptical"),
        new("scar", "Scar"),
        new("lightning", "Bolt"),
        new("starry", "Spark"),
        new("arch", "Dramatic"),
        new("notch", "Cut"),
        new("featherbrow", "Feathered"),
        new("worrydots", "Beaded"),
        new("railbrow", "Parallel"),
        new("spikebrow", "Spiked"),
        new("curls", "Curled"),
        new("asymbrow", "Arched cut"),
        new("blockbrow", "Square"),
        new("swoopbrow", "Swoop"),
        new("dashbrow", "Dashed"),
        new("stubbybrow", "Stubby")
    ];

    public static IReadOnlyList<StyleOption> Mouths { get; } =
    [
        new("smile", "Smile"),
        new("cat", "OwO"),
        new("grin", "Grin"),
        new("fang", "Fang"),
        new("blep", "Blep"),
        new("smirk", "Smirk"),
        new("kiss", "Cute :3"),
        new("beak", "Beak"),
        new("whistle", "Pout"),
        new("mustache", "Dapper"),
        new("buck", "Buck teeth"),
        new("tongue", "Tongue out"),
        new("wide", "Big laugh"),
        new("vampire", "Vampire"),
        new("grimace", "Grimace"),
        new("surprised", ":O"),
        new("chomp", "Munch"),
        new("mask", "Mask"),
        new("bubble", "Bubblegum"),
        new("snack", "Snack stick"),
        new("whistle_note", "Whistle"),
        new("pacifier", "Binky"),
        new("roar", "Roar"),
        new("crooked", "Crooked smile"),
        new("bubblegrin", "Toothy smile"),
        new("chirp", "Chirp"),
        new("squiggle", "Squiggle"),
        new("beanmouth", "Bean mouth"),
        new("zipper", "Zipper"),
        new("whiskersmile", "Double curl"),
        new("gasp", "Gasp"),
        new("tinyfang", "Single fang"),
        new("fishkiss", "Fish kiss"),
        new("foxgrin", "Fox smirk"),
        new("sharkteeth", "Shark grin"),
        new("heartlip", "Heart pout"),
        new("whistling", "O-whistle"),
        new("bigblep", "Mega blep"),
        new("tinybeak", "Chick beak"),
        new(None, "Quiet")
    ];

    public static IReadOnlyList<StyleOption> Cheeks { get; } =
    [
        new("blush", "Rosy"),
        new("freckles", "Freckles"),
        new("whiskers", "Whiskers"),
        new("stripes", "Anime"),
        new("hearts", "Hearts"),
        new("stars", "Stars"),
        new("bandaid", "Tape"),
        new("glow", "Neon blush"),
        new("swirls", "Swirls"),
        new("petalblush", "Petal blush"),
        new("boltcheek", "Lightning"),
        new("gemcheek", "Gem blush"),
        new("patchcheek", "Stitched patch"),
        new("splashcheek", "Splash"),
        new("cloudcheek", "Cloud blush"),
        new("dottedarc", "Dotted arc"),
        new("crescentblush", "Crescent blush"),
        new("waveblush", "Ripple blush"),
        new("ribbonblush", "Bow blush"),
        new(None, "Clean")
    ];

    public static IReadOnlyList<StyleOption> Glasses { get; } =
    [
        new(None, "None"),
        new("round", "Round"),
        new("shades", "Shades"),
        new("star", "Star shades"),
        new("monocle", "Monocle"),
        new("goggles", "Goggles"),
        new("patch", "Eyepatch"),
        new("holo", "Holo visor"),
        new("heart_frames", "Heart frames"),
        new("pixel_shades", "Deal with it"),
        new("aviator", "Aviator"),
        new("nerd", "Thick rims"),
        new("kamina", "Sharp visor"),
        new("swirl", "Swirl specs"),
        new("scouter", "Scouter"),
        new("domino", "Hero mask"),
        new("hexframes", "Hex frames"),
        new("cateye", "Cat-eye frames"),
        new("speedlens", "Wraparound"),
        new("halfmoon", "Half moons"),
        new("squarewire", "Square wire"),
        new("butterlens", "Butterfly frames"),
        new("tearlens", "Teardrop frames"),
        new("browline", "Browline"),
        new("octframes", "Octagonal frames"),
        new("crescentwire", "Rimless crescent")
    ];

    public static IReadOnlyList<StyleOption> Hats { get; } =
    [
        new(Auto, "Classic"),
        new(None, "None"),
        new("antenna", "Antenna"),
        new("sprout", "Sprout"),
        new("halo", "Halo"),
        new("crown", "Crown"),
        new("cap", "Cap"),
        new("beanie", "Beanie"),
        new("wizard", "Wizard"),
        new("headphones", "Headset"),
        new("bow", "Bow"),
        new("beret", "Beret"),
        new("tophat", "Top hat"),
        new("chef", "Chef"),
        new("flower", "Flower"),
        new("pirate", "Pirate"),
        new("witch", "Witch"),
        new("party", "Party"),
        new("headband", "Headband"),
        new("cowboy", "Cowboy"),
        new("viking", "Viking"),
        new("samurai", "Kabuto"),
        new("ninja", "Ninja"),
        new("straw", "Straw hat"),
        new("jester", "Jester"),
        new("oni", "Oni mask"),
        new("propeller", "Propeller"),
        new("bucket", "Bucket hat"),
        new("tiara", "Tiara"),
        new("onigiri", "Onigiri"),
        new("sharkfin", "Shark fin"),
        new("helmet", "Astro helm"),
        new("nurse", "Medic cap"),
        new("santa", "Pom hat"),
        new("cathood", "Cat hood"),
        new("seraph_halo", "Seraph halo"),
        new("duckie", "Duckie"),
        new("rainhood", "Rain hood"),
        new("tuliphat", "Tulip hat"),
        new("fez", "Fez"),
        new("mailcap", "Mail cap"),
        new("fortcap", "Winter trapper"),
        new("snailhat", "Snail hat"),
        new("beehat", "Bee bonnet"),
        new("paperboat", "Paper boat"),
        new("citruscap", "Citrus cap"),
        new("candlehat", "Birthday candle"),
        new("thiefhood", "Thief hood"),
        new("crown_mini", "Royal crown"),
        new("sakurahair", "Sakura clip"),
        new("demon_halo", "Dark halo"),
        new("detective", "Deerstalker"),
        new("headphones_cat", "Cat headset"),
        new("mushroom_cap", "Toadstool"),
        new("sleepcap", "Nightcap"),
        new("trikehorns", "Triceratops horns"),
        new("eggshellcap", "Eggshell cap"),
        new("paracrest", "Parasaurolophus crest"),
        new("raptorcrest", "Raptor plume")
    ];

    public static IReadOnlyList<StyleOption> Outfits { get; } =
    [
        new(Auto, "Classic"),
        new("bowtie", "Bow tie"),
        new("scarf", "Scarf"),
        new("hoodie", "Hoodie"),
        new("tie", "Necktie"),
        new("bib", "Apron"),
        new("armor", "Armor"),
        new("star", "Star badge"),
        new("heart", "Heart gem"),
        new("arc", "Arc core"),
        new("kimono", "Kimono"),
        new("bandana", "Bandana"),
        new("chain", "Gold chain"),
        new("sweater", "Sweater"),
        new("collar", "Dracula"),
        new("overalls", "Overalls"),
        new("suit", "Tuxedo"),
        new("jersey", "Jersey"),
        new("sailor", "Sailor"),
        new("cloak", "Cloak clasp"),
        new("frill", "Lace frill"),
        new("track", "Track zip"),
        new("labcoat", "Lab coat"),
        new("raincoat", "Raincoat"),
        new("vest", "Pocket vest"),
        new("poncho", "Poncho"),
        new("sash", "Sash"),
        new("puffer", "Puffer jacket"),
        new("gardenbib", "Garden bib"),
        new("medal", "Medal ribbon"),
        new("quilted", "Quilted jacket"),
        new("tunic", "Tunic"),
        new("lifesaver", "Life vest"),
        new("thief_vest", "Rogue vest"),
        new("cyber_suit", "Cyber armor"),
        new("royal_coat", "Royal coat"),
        new("maid_apron", "Frill apron"),
        new("chef_coat", "Chef coat"),
        new("wizard_robe", "Wizard robe"),
        new("ninja_wrap", "Shinobi wrap"),
        new("heart_sweater", "Love knit"),
        new(None, "Plain")
    ];

    public static IReadOnlyList<StyleOption> Tails { get; } =
    [
        new(None, "None"),
        new("cat", "Cat tail"),
        new("fox", "Fox tail"),
        new("devil", "Devil tail"),
        new("bunny", "Bunny puff"),
        new("dragon", "Dragon tail"),
        new("shark", "Shark tail"),
        new("mermaid", "Mermaid"),
        new("bolt", "Bolt tail"),
        new("plug", "Plug tail"),
        new("peacock", "Plume"),
        new("scorp", "Stinger"),
        new("dino", "Spikes"),
        new("squirrel", "Fluffy curl"),
        new("kitsune", "Three tails"),
        new("ribbon", "Streamers"),
        new("flame", "Ember tail"),
        new("leaftrail", "Leaf tail"),
        new("raccoon", "Raccoon tail"),
        new("seahorse", "Seahorse curl"),
        new("beaver", "Beaver tail"),
        new("rattler", "Rattle tail"),
        new("tasseltail", "Tassel tail"),
        new("pigtail", "Pig curl"),
        new("arrowtail", "Arrow tail"),
        new("swallowtail", "Swallow tail"),
        new("lanterntail", "Lantern tail"),
        new("crystal_tail", "Crystal tail"),
        new("cloud_tail", "Cloud puff"),
        new("lightning_tail", "Volt tail"),
        new("petal_tail", "Blossom tail"),
        new("cyber_tail", "Holo tail"),
        new("heart_tail", "Heart tip"),
        new("stegotail", "Stegosaurus tail"),
        new("rextail", "T. Rex tail"),
        new("longnecktaper", "Sauropod tail"),
        new("ankyloclub", "Ankylosaurus club"),
        new("spinopaddle", "Spinosaurus tail"),
        new("raptorfan", "Raptor tail fan")
    ];

    public static IReadOnlyList<StyleOption> Outlines { get; } =
    [
        new(Auto, "Auto"),
        new("dark", "Bold ink"),
        new("soft", "Soft tint"),
        new("gold", "Gold trim"),
        new("neon", "Neon edge"),
        new("sticker", "Sticker edge"),
        new("pastel", "Pastel ink"),
        new("rainbow", "Prism edge"),
        new("copper", "Copper"),
        new("aquaedge", "Aqua"),
        new("orchidedge", "Orchid"),
        new("emberedge", "Ember"),
        new("frostedge", "Frost"),
        new("mintedge", "Mint"),
        new("pencil", "Pencil"),
        new("stipple", "Stipple"),
        new("dashrim", "Dashed"),
        new("chalk", "Chalk"),
        new(None, "Lineless")
    ];

    public static IReadOnlyList<StyleOption> Backs { get; } =
    [
        new(None, "None"),
        new("angel", "Angel wings"),
        new("bat", "Bat wings"),
        new("fairy", "Fairy wings"),
        new("mecha", "Thrusters"),
        new("jetpack", "Jetpack"),
        new("cape", "Cape"),
        new("tail", "Fluffy tail"),
        new("shell", "Shell"),
        new("shark", "Shark fin"),
        new("dragon", "Dragon wings"),
        new("butterfly", "Butterfly"),
        new("backpack", "Backpack"),
        new("seraph", "Seraph"),
        new("swords", "Twin blades"),
        new("bigbow", "Giant bow"),
        new("cyber_wings", "Holo wings"),
        new("phoenix", "Phoenix"),
        new("halo_wheel", "Mech ring"),
        new("scabbard", "Scabbard"),
        new("leaf_cloak", "Leaf cape"),
        new("mothwings", "Moth wings"),
        new("dandelion", "Dandelion wings"),
        new("glider", "Glider"),
        new("fernback", "Fern fronds"),
        new("gearback", "Gear pack"),
        new("scrollpack", "Scroll pack"),
        new("sailback", "Twin sails"),
        new("kiteback", "Kite wings"),
        new("parachute", "Parachute"),
        new("scallopback", "Scallop shell"),
        new("bat_cape", "Phantom cape"),
        new("sakura_wings", "Petal wings"),
        new("crystal_wings", "Prism wings"),
        new("rocket_pack", "Rocket pack"),
        new("halo_rings", "Orbit rings"),
        new("thief_bag", "Loot sack"),
        new("stegoplates", "Stegosaurus plates"),
        new("ankyloscutes", "Ankylosaurus armor"),
        new("spinosail", "Spinosaurus sail"),
        new("raptorfeathers", "Raptor feathers")
    ];

    public static IReadOnlyList<StyleOption> Gestures { get; } =
    [
        new(None, "None"),
        new("peace", "Peace"),
        new("thumbsup", "Thumbs up"),
        new("middle", "Middle finger"),
        new("wave", "Wave"),
        new("rock", "Rock on"),
        new("ok", "OK"),
        new("heart", "Finger heart"),
        new("point", "Point"),
        new("fist", "Fist bump"),
        new("salute", "Salute"),
        new("flex", "Flex"),
        new("shrug", "Shrug"),
        new("callme", "Call me"),
        new("snap", "Finger gun"),
        new("clap", "Clap"),
        new("pray", "Pray"),
        new("crossed", "Luck"),
        new("vulcan", "Vulcan"),
        new("highfive", "High five"),
        new("pinkypromise", "Pinky promise"),
        new("tiphat", "Hat tip"),
        new("hush", "Shush"),
        new("thumbdown", "Thumbs down"),
        new("pinch", "Pinch"),
        new("fanfingers", "Finger fan"),
        new("scoop", "Cupped hand"),
        new("countthree", "Three fingers"),
        new("knock", "Knock knock")
    ];

    public static IReadOnlyList<StyleOption> Props { get; } =
    [
        new(None, "None"),
        new("sparkles", "Sparkles"),
        new("hearts", "Hearts"),
        new("music", "Notes"),
        new("fire", "Flames"),
        new("orbit", "Orbit ring"),
        new("coffee", "Coffee"),
        new("wand", "Star wand"),
        new("balloon", "Balloon"),
        new("gamepad", "Gamepad"),
        new("lantern", "Lantern"),
        new("sword", "Sword"),
        new("shield", "Shield"),
        new("book", "Book"),
        new("bubbletea", "Bubble tea"),
        new("katana", "Katana"),
        new("staff", "Staff"),
        new("guitar", "Guitar"),
        new("pizza", "Pizza"),
        new("orb", "Crystal orb"),
        new("trophy", "Trophy"),
        new("mic", "Mic"),
        new("camera", "Camera"),
        new("flag", "Flag"),
        new("skateboard", "Skateboard"),
        new("ramen", "Ramen"),
        new("laptop", "Laptop"),
        new("rose", "Rose"),
        new("shuriken", "Shuriken"),
        new("plush", "Mini plush"),
        new("umbrella", "Parasol"),
        new("teapot", "Teapot"),
        new("donut", "Doughnut"),
        new("hourglassprop", "Hourglass"),
        new("wateringcan", "Watering can"),
        new("paintbrush", "Paintbrush"),
        new("telescope", "Telescope"),
        new("paperfan", "Paper fan"),
        new("keyprop", "Brass key"),
        new("cassette", "Cassette"),
        new("pie", "Pie slice"),
        new("boba_prop", "Boba tea"),
        new("dagger_prop", "Rogue dagger"),
        new("rose_prop", "Red rose"),
        new("katana_prop", "Shadow katana"),
        new("gamepad_prop", "Retro pad"),
        new("potion_prop", "Potion flask"),
        new("lantern_prop", "Glow lantern"),
        new("crystal_prop", "Arc crystal"),
        new("fossil_prop", "Ammonite fossil"),
        new("fern_prop", "Fern sprig"),
        new("amber_prop", "Amber fossil")
    ];

    public static IReadOnlyList<StyleOption> Auras { get; } =
    [
        new(None, "None"),
        new("ring", "Halo ring"),
        new("sunburst", "Rays"),
        new("neon", "Neon glow"),
        new("sakura", "Petals"),
        new("bubbles", "Bubbles"),
        new("stars", "Star ring"),
        new("flames", "Embers"),
        new("lightning", "Sparks"),
        new("snow", "Snowfall"),
        new("runes", "Magic ring"),
        new("glitch", "Glitch"),
        new("confetti", "Confetti"),
        new("fire_ring", "Halo fire"),
        new("rainbow", "Rainbow"),
        new("love_orbit", "Love orbit"),
        new("pixels", "Pixels"),
        new("galaxy", "Nebula"),
        new("raincloud", "Rain shower"),
        new("trefoil", "Clover swirl"),
        new("comets", "Comets"),
        new("bats", "Bats"),
        new("candles", "Candle lights"),
        new("kites", "Kites"),
        new("autumn", "Autumn leaves"),
        new("orbits", "Orbital moons"),
        new("bloom", "Wildflower halo"),
        new("fizz", "Fizz")
    ];

    public static IReadOnlyList<StyleOption> Feet { get; } =
    [
        new("paws", "Paws"),
        new("boots", "Boots"),
        new("sneakers", "Sneakers"),
        new("hover", "Hover"),
        new("wheels", "Rollers"),
        new("springs", "Springs"),
        new("flippers", "Flippers"),
        new("claws", "Talons"),
        new("skates", "Skates"),
        new("slippers", "Slippers"),
        new("rockets", "Jets"),
        new("sandals", "Sandals"),
        new("rainboots", "Rain boots"),
        new("ballet", "Ballet shoes"),
        new("hooves", "Hooves"),
        new("icecleats", "Ice cleats"),
        new("duckfeet", "Webbed feet"),
        new("pokosocks", "Striped socks"),
        new("crawler", "Tank treads"),
        new("corksoles", "Cork clogs"),
        new("snowshoes", "Snowshoes"),
        new("dinotoes", "Dinosaur toes"),
        new("sauropodfeet", "Sauropod feet"),
        new("raptorclaws", "Raptor claws"),
        new(None, "None")
    ];

    public static IReadOnlyList<StyleOption> Patterns { get; } =
    [
        new("solid", "Clean"),
        new("belly", "Belly"),
        new("gradient", "Ombre"),
        new("spots", "Spots"),
        new("stripes", "Tabby"),
        new("cosmic", "Cosmic"),
        new("tuxedo", "Tuxedo"),
        new("grid", "Cyber"),
        new("hearts", "Hearts"),
        new("cow", "Cow"),
        new("zigzag", "Zigzag"),
        new("checker", "Checker"),
        new("calico", "Calico"),
        new("scanlines", "Scanlines"),
        new("band", "Stripe band"),
        new("polka", "Polka dots"),
        new("panda", "Panda"),
        new("camo", "Camo"),
        new("circuit", "Circuit"),
        new("half", "Two-tone"),
        new("diamonds", "Argyle"),
        new("fishscale", "Fish scales"),
        new("mountains", "Mountain print"),
        new("daisyprint", "Daisy print"),
        new("honeycomb", "Honeycomb"),
        new("sprinkles", "Sprinkles"),
        new("raindrops", "Rain print"),
        new("wavegrid", "Wave print"),
        new("crosshatch", "Crosshatch"),
        new("terrazzo", "Terrazzo"),
        new("heartprint", "Heart print"),
        new("starprint", "Star print"),
        new("boltprint", "Bolt print"),
        new("sakuraprint", "Sakura print"),
        new("circuitprint", "Microchip"),
        new("camoprint", "Camo blobs")
    ];

    public static IReadOnlyList<StyleOption> Vibes { get; } =
    [
        new("bouncy", "Bouncy"),
        new("calm", "Chill"),
        new("zoomies", "Zoomies"),
        new("sleepy", "Sleepy"),
        new("hyper", "Hyper"),
        new("floaty", "Floaty"),
        new("tiptoe", "Tiptoe"),
        new("stroll", "Stroll"),
        new("waggle", "Waggle"),
        new("pogo", "Pogo"),
        new("shuffle", "Shuffle"),
        new("sway", "Sway"),
        new("drift", "Drift"),
        new("jitter", "Jitter"),
        new("march", "March"),
        new("glide", "Glide")
    ];

    public static IReadOnlyList<StyleOption> RoamStyles { get; } =
    [
        new("floor", "Bottom edge"),
        new("anywhere", "Anywhere"),
        new("edges", "Screen edges"),
        new("bounce", "DVD bounce")
    ];

    public static IReadOnlyList<StyleOption> RoamSpeeds { get; } =
    [
        new("chill", "Chill"),
        new("normal", "Normal"),
        new("fast", "Fast"),
        new("turbo", "Turbo")
    ];

    public static IReadOnlyList<StyleOption> CursorModes { get; } =
    [
        new("auto", "Auto"),
        new("dodge", "Dodge cursor"),
        new("chase", "Chase cursor"),
        new("orbit", "Orbit cursor")
    ];

    public static IReadOnlyList<ColorOption> BodySwatches { get; } = BuildSwatches("Classic",
    [
        ("#FFFDF9", "Cream"),
        ("#FCE7F3", "Sakura"),
        ("#E0F2FE", "Sky"),
        ("#DCFCE7", "Mint"),
        ("#FEF3C7", "Butter"),
        ("#EDE9FE", "Lavender"),
        ("#FFE4E6", "Peach"),
        ("#E2E8F0", "Silver"),
        ("#334155", "Slate"),
        ("#1E1B4B", "Indigo"),
        ("#18181B", "Onyx"),
        ("#DC2626", "Ruby"),
        ("#FBCFE8", "Bubblegum"),
        ("#CCFBF1", "Seafoam"),
        ("#FED7AA", "Apricot"),
        ("#DDD6FE", "Lilac"),
        ("#1F2937", "Charcoal"),
        ("#FDE68A", "Gold"),
        ("#F7EDD9", "Oat"),
        ("#F4CFB3", "Sand"),
        ("#DCB5A6", "Clay"),
        ("#A7C9A3", "Sage"),
        ("#D9EDD8", "Pistachio"),
        ("#BACAE4", "Periwinkle"),
        ("#B7DFDE", "Lagoon"),
        ("#F0C4A2", "Papaya"),
        ("#D8BCC8", "Heather"),
        ("#483F54", "Blackberry")
    ]);

    public static IReadOnlyList<ColorOption> AccentSwatches { get; } = BuildSwatches("Classic",
    [
        ("#3B82F6", "Cobalt"),
        ("#06B6D4", "Cyan"),
        ("#10B981", "Emerald"),
        ("#F59E0B", "Gold"),
        ("#F97316", "Coral"),
        ("#EF4444", "Crimson"),
        ("#EC4899", "Rose"),
        ("#A855F7", "Violet"),
        ("#6366F1", "Indigo"),
        ("#84CC16", "Lime"),
        ("#1E293B", "Obsidian"),
        ("#F8FAFC", "Pearl"),
        ("#14B8A6", "Teal"),
        ("#D946EF", "Fuchsia"),
        ("#0EA5E9", "Sky"),
        ("#E11D48", "Cherry"),
        ("#34D399", "Mint"),
        ("#FDE047", "Sunburst"),
        ("#B86842", "Copper"),
        ("#3D7C59", "Fern"),
        ("#215D62", "Deep teal"),
        ("#6757AC", "Iris"),
        ("#E890A4", "Peony"),
        ("#8BA3D6", "Cornflower"),
        ("#B33951", "Cranberry"),
        ("#E6AB50", "Marigold"),
        ("#B28A60", "Bronze"),
        ("#826D88", "Mulberry")
    ]);

    public static IReadOnlyList<ColorOption> DetailSwatches { get; } = BuildSwatches("Classic",
    [
        ("#F472B6", "Pink"),
        ("#38BDF8", "Sky"),
        ("#FACC15", "Sun"),
        ("#34D399", "Mint"),
        ("#FB923C", "Tangerine"),
        ("#F43F5E", "Berry"),
        ("#C084FC", "Orchid"),
        ("#FBBF24", "Honey"),
        ("#94A3B8", "Frost"),
        ("#FFFFFF", "White"),
        ("#1F2937", "Charcoal"),
        ("#4ADE80", "Neon"),
        ("#FDBA74", "Peach"),
        ("#22D3EE", "Aqua"),
        ("#A78BFA", "Lavender"),
        ("#FB7185", "Rose"),
        ("#A3E635", "Lime"),
        ("#F59E0B", "Amber"),
        ("#F5DFB5", "Vanilla"),
        ("#BA7A68", "Cinnamon"),
        ("#E86F51", "Persimmon"),
        ("#A7CE71", "Pear"),
        ("#4D7D67", "Cypress"),
        ("#73CFCE", "Pool"),
        ("#7473A6", "Iris"),
        ("#DB9FCB", "Orchid"),
        ("#9C4669", "Plum"),
        ("#48526E", "Twilight")
    ]);

    public static IReadOnlyList<PetPreset> Presets { get; } =
    [
        new("Default", PetAppearance.Default),
        new("Mecha Ace", new("mecha", "mecha", "visor", "smirk", "stripes", "none", "none", "arc", "mecha", "orbit", "boots", "grid", "zoomies", "#E2E8F0", "#2563EB", "#38BDF8", 1.05, "focused", "ring")),
        new("Barista", new("round", "bear", "chill", "smile", "freckles", "round", "beret", "scarf", "none", "coffee", "boots", "belly", "calm", "#FDE6C4", "#92400E", "#FB7185", 1.0, "soft", "none")),
        new("Wizard", new("pear", "fox", "star", "cat", "stars", "none", "wizard", "bowtie", "cape", "wand", "paws", "cosmic", "bouncy", "#312E81", "#F59E0B", "#38BDF8", 1.0, "happy", "stars")),
        new("Angel", new("cloud", "none", "big", "smile", "blush", "none", "halo", "heart", "angel", "sparkles", "hover", "gradient", "calm", "#FFFDF9", "#38BDF8", "#FACC15", 1.0, "soft", "sunburst")),
        new("Imp", new("bean", "devil", "cat", "fang", "stripes", "none", "headphones", "hoodie", "bat", "fire", "sneakers", "tuxedo", "zoomies", "#DC2626", "#18181B", "#FACC15", 1.0, "focused", "neon")),
        new("Cyber DJ", new("squircle", "cat", "visor", "grin", "stripes", "shades", "headphones", "hoodie", "jetpack", "music", "sneakers", "gradient", "zoomies", "#111827", "#06B6D4", "#EC4899", 1.05, "none", "neon")),
        new("Sakura", new("round", "bunny", "sparkle", "blep", "hearts", "none", "flower", "bowtie", "tail", "hearts", "paws", "belly", "bouncy", "#FCE7F3", "#EC4899", "#34D399", .95, "soft", "sakura")),
        new("Monarch", new("pear", "none", "dot", "mustache", "blush", "monocle", "crown", "tie", "cape", "sparkles", "none", "gradient", "calm", "#38BDF8", "#F59E0B", "#E11D48", 1.1, "thick", "sunburst")),
        new("Spirit", new("ghost", "fin", "spiral", "blep", "stars", "patch", "beanie", "scarf", "tail", "lantern", "hover", "cosmic", "sleepy", "#F1F5F9", "#8B5CF6", "#38BDF8", 1.0, "worried", "ring")),
        new("Chef", new("round", "bear", "sparkle", "kiss", "blush", "none", "chef", "bib", "none", "coffee", "paws", "tuxedo", "bouncy", "#FFFDF9", "#EF4444", "#FBBF24", 1.0, "happy", "none")),
        new("Knight", new("cube", "elf", "dot", "smirk", "none", "none", "crown", "armor", "cape", "sparkles", "boots", "solid", "bouncy", "#E2E8F0", "#3B82F6", "#FACC15", 1.05, "focused", "sunburst")),
        new("Shark", new("bean", "fin", "cat", "grin", "stripes", "none", "cap", "hoodie", "shark", "none", "sneakers", "belly", "zoomies", "#E0F2FE", "#0284C7", "#FFFFFF", 1.05, "focused", "bubbles")),
        new("Puppy", new("squircle", "floppy", "big", "blep", "freckles", "none", "sprout", "scarf", "tail", "balloon", "paws", "spots", "bouncy", "#FEF3C7", "#D97706", "#F472B6", .95, "worried", "none")),
        new("Gamer", new("cube", "cat", "sparkle", "fang", "stripes", "goggles", "tophat", "hoodie", "jetpack", "gamepad", "wheels", "grid", "zoomies", "#1E1B4B", "#A855F7", "#4ADE80", 1.0, "happy", "neon")),
        new("Astronaut", new("round", "none", "visor", "smile", "none", "none", "antenna", "star", "jetpack", "orbit", "boots", "solid", "calm", "#F8FAFC", "#1E293B", "#F97316", 1.0, "soft", "stars")),
        new("Reindeer", new("bean", "antler", "big", "smile", "blush", "none", "none", "scarf", "tail", "lantern", "paws", "belly", "bouncy", "#B45309", "#DC2626", "#FFFDF9", 1.0, "happy", "none")),
        new("Frog", new("round", "none", "big", "grin", "blush", "none", "crown", "none", "none", "none", "paws", "belly", "calm", "#84CC16", "#166534", "#FACC15", .95, "none", "none")),
        new("Pirate", new("pear", "bear", "dot", "smirk", "stripes", "patch", "tophat", "tie", "cape", "lantern", "boots", "stripes", "bouncy", "#FDE6C4", "#1F2937", "#DC2626", 1.05, "focused", "none")),
        new("Penguin", new("bean", "none", "dot", "beak", "blush", "none", "beanie", "scarf", "none", "none", "paws", "tuxedo", "calm", "#18181B", "#F8FAFC", "#F59E0B", .95, "none", "none")),
        new("Fairy", new("star", "elf", "sparkle", "kiss", "hearts", "none", "flower", "heart", "fairy", "wand", "hover", "gradient", "bouncy", "#EDE9FE", "#C084FC", "#F472B6", .9, "happy", "sakura")),
        new("Robot", new("cube", "mecha", "visor", "whistle", "none", "goggles", "antenna", "armor", "mecha", "gamepad", "wheels", "grid", "zoomies", "#94A3B8", "#0EA5E9", "#FACC15", 1.0, "unibrow", "ring")),
        new("Vampire", new("pear", "devil", "cat", "fang", "none", "monocle", "tophat", "bowtie", "bat", "lantern", "boots", "tuxedo", "calm", "#E2E8F0", "#7F1D1D", "#18181B", 1.0, "thick", "none")),
        new("Turtle", new("round", "none", "chill", "smile", "freckles", "round", "cap", "none", "shell", "coffee", "paws", "spots", "sleepy", "#86EFAC", "#15803D", "#FBBF24", 1.0, "soft", "bubbles")),
        new("Rock star", new("squircle", "fox", "star", "grin", "stars", "shades", "headphones", "tie", "cape", "music", "sneakers", "stripes", "zoomies", "#18181B", "#EF4444", "#FACC15", 1.1, "focused", "sunburst")),
        new("Lovebug", new("heart", "bunny", "heart", "kiss", "hearts", "none", "bow", "heart", "fairy", "hearts", "hover", "solid", "bouncy", "#FFE4E6", "#E11D48", "#F472B6", .95, "happy", "sakura")),
        new("Kaiju", new("bean", "fin", "spiral", "fang", "stripes", "none", "crown", "none", "tail", "fire", "boots", "spots", "zoomies", "#10B981", "#064E3B", "#F97316", 1.15, "thick", "neon", "dragon", "bolt", "dark")),
        new("Samurai", new("squircle", "none", "fire", "smirk", "none", "none", "samurai", "kimono", "cape", "katana", "boots", "solid", "calm", "#F8FAFC", "#DC2626", "#FACC15", 1.05, "focused", "flames", "none", "moon", "gold", "#EF4444")),
        new("Kitsune", new("round", "fox", "crescent", "cat", "blush", "none", "oni", "kimono", "none", "orb", "paws", "gradient", "bouncy", "#FFFDF9", "#F97316", "#F43F5E", 1.0, "soft", "runes", "fox", "gem", "gold", "#F59E0B")),
        new("Cyber Ninja", new("mecha", "cat", "cyber", "smirk", "stripes", "none", "ninja", "bandana", "jetpack", "katana", "sneakers", "grid", "zoomies", "#111827", "#06B6D4", "#A855F7", 1.05, "focused", "lightning", "bolt", "bolt", "neon", "#38BDF8")),
        new("Celestial", new("star", "elf", "diamond", "smile", "stars", "none", "halo", "star", "angel", "staff", "hover", "cosmic", "calm", "#1E1B4B", "#6366F1", "#FACC15", 1.05, "soft", "stars", "mermaid", "moon", "gold", "#FDE68A")),
        new("Cool Rebel", new("catloaf", "cat", "smug", "smirk", "none", "pixel_shades", "beanie", "chain", "none", "skateboard", "sneakers", "solid", "zoomies", "#334155", "#18181B", "#F59E0B", 1.0, "raised", "glitch", "cat", "none", "dark", "", "middle")),
        new("Peace Idol", new("round", "bunny", "anime", "kiss", "hearts", "heart_frames", "tiara", "bowtie", "bigbow", "mic", "paws", "hearts", "bouncy", "#FCE7F3", "#EC4899", "#38BDF8", 1.0, "happy", "confetti", "bunny", "star", "soft", "#EC4899", "peace")),
        new("Champ", new("pudding", "bear", "star", "wide", "blush", "none", "cap", "jersey", "cape", "trophy", "boots", "band", "bouncy", "#FEF3C7", "#EF4444", "#FACC15", 1.05, "happy", "sunburst", "none", "none", "auto", "", "thumbsup")),
        new("Rock Starlet", new("flame", "ram", "fire", "grin", "stripes", "shades", "headphones", "collar", "bat", "guitar", "claws", "checker", "zoomies", "#18181B", "#EF4444", "#FACC15", 1.05, "focused", "fire_ring", "devil", "bolt", "neon", "#F97316", "rock")),
        new("Duckie", new("chibi", "shiba", "happy_arc", "bubble", "blush", "round", "duckie", "sailor", "none", "umbrella", "flippers", "half", "bouncy", "#FFFDF9", "#FACC15", "#F472B6", 1.0, "happy", "bubbles", "ribbon", "blossom", "pastel", "", "wave")),
        new("Astro Ace", new("capsule", "radar", "target", "smirk", "glow", "holo", "helmet", "track", "cyber_wings", "orbit", "rockets", "circuit", "floaty", "#E0F2FE", "#0EA5E9", "#22D3EE", 1.05, "focused", "galaxy", "plug", "halodot", "sticker", "#22D3EE", "salute")),
        new("Gamer Gremlin", new("onigiri", "cat", "laser", "snack", "swirls", "nerd", "cathood", "hoodie", "halo_wheel", "laptop", "sneakers", "grid", "hyper", "#EDE9FE", "#A855F7", "#4ADE80", 1.0, "notch", "pixels", "squirrel", "stitch", "dark", "#4ADE80", "snap")),
        new("Phoenix Mage", new("flame", "royal", "starburst", "roar", "glow", "none", "seraph_halo", "cloak", "phoenix", "staff", "hover", "gradient", "floaty", "#FEF3C7", "#F97316", "#FACC15", 1.08, "arch", "fire_ring", "flame", "crown", "gold", "#EF4444", "pray")),
        new("Cozy Idol", new("acorn", "plume", "love_swirl", "pacifier", "hearts", "heart_frames", "flower", "frill", "bigbow", "plush", "slippers", "polka", "bouncy", "#FBCFE8", "#EC4899", "#FDE047", .95, "starry", "love_orbit", "kitsune", "blossom", "rainbow", "#EC4899", "heart")),
        new("Street Skater", new("prism", "wolf", "smug", "grin", "bandaid", "kamina", "cap", "track", "scabbard", "skateboard", "skates", "camo", "hyper", "#334155", "#14B8A6", "#F59E0B", 1.05, "notch", "glitch", "flame", "bolt", "sticker", "#14B8A6", "callme")),
        new("Rain Garden", PetAppearance.Default with
        {
            Body = "dumpling", Ears = "petalears", Hat = "rainhood", Outfit = "raincoat", Feet = "rainboots",
            Pattern = "raindrops", Aura = "raincloud", Prop = "wateringcan", Vibe = "stroll", AccentColor = "#E6AB50"
        }),
        new("Night Moth", PetAppearance.Default with
        {
            Body = "lantern", Ears = "moth", Eyes = "mooneye", Back = "mothwings", Aura = "candles",
            Pattern = "diamonds", Outline = "orchidedge", Vibe = "drift", BodyColor = "#483F54"
        }),
        new("Teatime", PetAppearance.Default with
        {
            Body = "muffin", Ears = "lamb", Cheeks = "petalblush", Hat = "fez", Outfit = "quilted",
            Prop = "teapot", Feet = "corksoles", Outline = "copper", BodyColor = "#F4CFB3"
        }),
        new("Postmaster", PetAppearance.Default with
        {
            Body = "toast", Glasses = "browline", Hat = "mailcap", Outfit = "sash", Back = "scrollpack",
            Pattern = "crosshatch", Gesture = "tiphat", Vibe = "march", AccentColor = "#215D62"
        }),
        new("Tide Pool", PetAppearance.Default with
        {
            Body = "jellybean", Ears = "sealion", Mouth = "fishkiss", Outfit = "lifesaver", Tail = "seahorse",
            Back = "scallopback", Pattern = "fishscale", Feet = "duckfeet", BodyColor = "#B7DFDE"
        }),
        new("Snow Day", PetAppearance.Default with
        {
            Body = "snowball", Eyes = "frosteye", Hat = "fortcap", Outfit = "puffer", Feet = "snowshoes",
            Cheeks = "cloudcheek", Mark = "snowmark", Outline = "frostedge", AccentColor = "#8BA3D6"
        }),
        new("Kite Flyer", PetAppearance.Default with
        {
            Body = "pillow", Hat = "paperboat", Back = "kiteback", Aura = "kites", Prop = "paperfan",
            Gesture = "highfive", Feet = "sandals", Vibe = "glide", AccentColor = "#B33951"
        }),
        new("Forest Scout", PetAppearance.Default with
        {
            Body = "pinecone", Ears = "deer", Brows = "featherbrow", Mark = "compass", Outfit = "vest",
            Back = "fernback", Tail = "raccoon", Feet = "hooves", BodyColor = "#A7C9A3"
        }),
        new("Birthday Buddy", PetAppearance.Default with
        {
            Body = "pancake", Eyes = "daisyeye", Hat = "candlehat", Mouth = "bubblegrin", Pattern = "sprinkles",
            Prop = "pie", Gesture = "countthree", Vibe = "pogo", AccentColor = "#E890A4"
        }),
        new("Stargazer", PetAppearance.Default with
        {
            Body = "crescent", Ears = "robotdish", Eyes = "ringeye", Glasses = "hexframes", Mark = "planetmark",
            Prop = "telescope", Aura = "comets", Outline = "dashrim", Vibe = "sway", BodyColor = "#BACAE4"
        }),
        new("Stegosaurus", PetAppearance.Default with
        {
            Body = "stegosaurus", Ears = None, Eyes = "big", Mouth = "smile", Cheeks = "freckles",
            Hat = None, Outfit = None, Back = "stegoplates", Tail = "stegotail", Feet = "claws",
            Pattern = "belly", Outline = "soft", BodyColor = "#76BF83", AccentColor = "#54885C", DetailColor = "#FFC77D"
        }),
        new("T. Rex", PetAppearance.Default with
        {
            Body = "trex", Ears = None, Eyes = "big", Brows = "focused", Mouth = "fang",
            Hat = None, Outfit = None, Tail = "rextail", Feet = "dinotoes", Pattern = "stripes",
            Vibe = "zoomies", BodyColor = "#E58B51", AccentColor = "#A13F45", DetailColor = "#FFE6A9"
        }),
        new("Triceratops", PetAppearance.Default with
        {
            Body = "triceratops", Ears = None, Eyes = "happy_arc", Mouth = "tinybeak",
            Hat = "trikehorns", Outfit = None, Tail = "rextail", Feet = "sauropodfeet", Pattern = "spots",
            Vibe = "stroll", BodyColor = "#BE91CA", AccentColor = "#764A93", DetailColor = "#FFF1CF"
        }),
        new("Brachiosaurus", PetAppearance.Default with
        {
            Body = "brachiosaurus", Ears = None, Eyes = "chill", Mouth = "smile",
            Hat = None, Outfit = None, Tail = "longnecktaper", Feet = "sauropodfeet", Prop = "fern_prop", Pattern = "belly",
            Vibe = "calm", BodyColor = "#AAD39E", AccentColor = "#498666", DetailColor = "#E9F2AD"
        }),
        new("Ankylosaurus", PetAppearance.Default with
        {
            Body = "ankylosaurus", Ears = None, Eyes = "chill", Mouth = "smirk", Cheeks = "freckles",
            Hat = None, Outfit = None, Back = "ankyloscutes", Tail = "ankyloclub", Feet = "sauropodfeet",
            Vibe = "stroll", BodyColor = "#D9AC78", AccentColor = "#80564F", DetailColor = "#F9DBA9"
        }),
        new("Spinosaurus", PetAppearance.Default with
        {
            Body = "spinosaurus", Ears = None, Eyes = "big", Mouth = "sharkteeth",
            Hat = None, Outfit = None, Back = "spinosail", Tail = "spinopaddle", Feet = "dinotoes",
            Pattern = "stripes", Vibe = "sway", BodyColor = "#71BDCB", AccentColor = "#355E8B", DetailColor = "#FFA17F"
        }),
        new("Parasaurolophus", PetAppearance.Default with
        {
            Body = "parasaurolophus", Ears = None, Eyes = "chill", Mouth = "tinybeak", Cheeks = "freckles",
            Hat = "paracrest", Outfit = None, Tail = "longnecktaper", Feet = "sauropodfeet",
            Pattern = "belly", Vibe = "stroll", BodyColor = "#D3D586", AccentColor = "#587E58", DetailColor = "#F7E4AB"
        }),
        new("Carnotaurus", PetAppearance.Default with
        {
            Body = "carnotaurus", Ears = "carnotaurhorns", Eyes = "cat", Brows = "focused", Mouth = "fang",
            Hat = None, Outfit = None, Tail = "rextail", Feet = "dinotoes", Pattern = "spots",
            Vibe = "pogo", BodyColor = "#CB7482", AccentColor = "#753B56", DetailColor = "#FFDEB4"
        }),
        new("Amber Raptor", PetAppearance.Default with
        {
            Body = "velociraptor", Ears = None, Eyes = "big", Brows = "raised", Mouth = "foxgrin", Cheeks = "freckles",
            Hat = "raptorcrest", Outfit = None, Back = "raptorfeathers", Tail = "raptorfan", Feet = "raptorclaws",
            Prop = "amber_prop", Pattern = "belly", Vibe = "zoomies", Outline = "dark",
            BodyColor = "#66C9BC", AccentColor = "#C87A37", DetailColor = "#FFE0A1"
        }),
        new("Mochi Stego", PetAppearance.Default with
        {
            Body = "round", Ears = None, Eyes = "happy_arc", Mouth = "bubblegrin", Cheeks = "freckles",
            Hat = None, Outfit = None, Back = "stegoplates", Tail = "stegotail", Feet = "sauropodfeet",
            Pattern = "belly", Outline = "pastel", BodyColor = "#FFCAD6", AccentColor = "#B65275", DetailColor = "#FFB485"
        }),
        new("Crystal Triceratops", PetAppearance.Default with
        {
            Body = "gem", Ears = None, Eyes = "sparkle", Mouth = "tinybeak", Cheeks = "gemcheek",
            Hat = "trikehorns", Outfit = None, Tail = "rextail", Feet = "sauropodfeet", Prop = "crystal_prop",
            Pattern = "gradient", Vibe = "calm", Outline = "gold",
            BodyColor = "#B7B6F3", AccentColor = "#544E9C", DetailColor = "#FDE4A4"
        }),
        new("Cloud Spinosaurus", PetAppearance.Default with
        {
            Body = "cloud", Ears = None, Eyes = "chill", Mouth = "sharkteeth", Cheeks = "cloudcheek",
            Hat = None, Outfit = None, Back = "spinosail", Tail = "spinopaddle", Feet = "hover",
            Pattern = "gradient", Vibe = "drift", Outline = "soft",
            BodyColor = "#D2E7F8", AccentColor = "#4A779F", DetailColor = "#F3C681"
        }),
        new("Voxel Raptor", PetAppearance.Default with
        {
            Body = "cube", Ears = None, Eyes = "cyber", Mouth = "foxgrin", Cheeks = None,
            Hat = "raptorcrest", Outfit = None, Back = "raptorfeathers", Tail = "raptorfan", Feet = "raptorclaws",
            Pattern = "grid", Vibe = "zoomies", Outline = "dark",
            BodyColor = "#6EBA8B", AccentColor = "#315B47", DetailColor = "#E9EE9A"
        })
    ];

    public static double CombinationCount { get; } =
        (double)Bodies.Count * Ears.Count * Eyes.Count * Brows.Count * Marks.Count * Mouths.Count * Cheeks.Count * Glasses.Count *
        Hats.Count * Outfits.Count * Backs.Count * Tails.Count * Props.Count * Gestures.Count * Auras.Count * Feet.Count * Patterns.Count * Outlines.Count * Vibes.Count;

    public static string NormalizeBody(string? value) => NormalizeFrom(value, Bodies, "squircle");
    public static string NormalizeEars(string? value) => NormalizeFrom(value, Ears, Auto);
    public static string NormalizeEyes(string? value) => NormalizeFrom(value, Eyes, "dot");
    public static string NormalizeBrows(string? value) => NormalizeFrom(value, Brows, None);
    public static string NormalizeMouth(string? value) => NormalizeFrom(value, Mouths, "smile");
    public static string NormalizeCheeks(string? value) => NormalizeFrom(value, Cheeks, "blush");
    public static string NormalizeGlasses(string? value) => NormalizeFrom(value, Glasses, None);
    public static string NormalizeHat(string? value) => NormalizeFrom(value, Hats, Auto);
    public static string NormalizeOutfit(string? value) => NormalizeFrom(value, Outfits, Auto);
    public static string NormalizeBack(string? value) => NormalizeFrom(value, Backs, None);
    public static string NormalizeProp(string? value) => NormalizeFrom(value, Props, None);
    public static string NormalizeGesture(string? value) => NormalizeFrom(value, Gestures, None);
    public static string NormalizeAura(string? value) => NormalizeFrom(value, Auras, None);
    public static string NormalizeTail(string? value) => NormalizeFrom(value, Tails, None);
    public static string NormalizeMark(string? value) => NormalizeFrom(value, Marks, None);
    public static string NormalizeOutline(string? value) => NormalizeFrom(value, Outlines, Auto);
    public static string NormalizeFeet(string? value) => NormalizeFrom(value, Feet, "paws");
    public static string NormalizePattern(string? value) => NormalizeFrom(value, Patterns, "solid");
    public static string NormalizeVibe(string? value) => NormalizeFrom(value, Vibes, "bouncy");
    public static string NormalizeRoamStyle(string? value, bool freeRoamFallback = false)
    {
        if (string.IsNullOrWhiteSpace(value)) return freeRoamFallback ? "anywhere" : "floor";
        return NormalizeFrom(value, RoamStyles, freeRoamFallback ? "anywhere" : "floor");
    }
    public static string NormalizeRoamSpeed(string? value) => NormalizeFrom(value, RoamSpeeds, "normal");
    public static string NormalizeCursorMode(string? value) => NormalizeFrom(value, CursorModes, "auto");
    public static double ClampSize(double size) => double.IsFinite(size) ? Math.Round(Math.Clamp(size, MinSize, MaxSize), 2) : 1.0;

    public static void Apply(PetAppearance source, AppSettings target)
    {
        target.PetBody = NormalizeBody(source.Body);
        target.PetEars = NormalizeEars(source.Ears);
        target.PetEyes = NormalizeEyes(source.Eyes);
        target.PetBrows = NormalizeBrows(source.Brows);
        target.PetMouth = NormalizeMouth(source.Mouth);
        target.PetCheeks = NormalizeCheeks(source.Cheeks);
        target.PetGlasses = NormalizeGlasses(source.Glasses);
        target.PetHat = NormalizeHat(source.Hat);
        target.PetOutfit = NormalizeOutfit(source.Outfit);
        target.PetBack = NormalizeBack(source.Back);
        target.PetProp = NormalizeProp(source.Prop);
        target.PetGesture = NormalizeGesture(source.Gesture);
        target.PetAura = NormalizeAura(source.Aura);
        target.PetTail = NormalizeTail(source.Tail);
        target.PetMark = NormalizeMark(source.Mark);
        target.PetOutline = NormalizeOutline(source.Outline);
        target.PetFeet = NormalizeFeet(source.Feet);
        target.PetPattern = NormalizePattern(source.Pattern);
        target.PetVibe = NormalizeVibe(source.Vibe);
        target.PetBodyColor = AppearanceOptions.NormalizeHex(source.BodyColor);
        target.PetAccentColor = AppearanceOptions.NormalizeHex(source.AccentColor);
        target.PetDetailColor = AppearanceOptions.NormalizeHex(source.DetailColor);
        target.PetEyeColor = AppearanceOptions.NormalizeHex(source.EyeColor);
        target.PetSize = ClampSize(source.Size);
    }

    public static PetAppearance Randomize(Random? random = null)
    {
        var rng = random ?? Random.Shared;
        string Pick(IReadOnlyList<StyleOption> items, bool skipFirstIfRare = false)
        {
            int start = skipFirstIfRare && items.Count > 1 && rng.Next(4) > 0 ? 1 : 0;
            return items[rng.Next(start, items.Count)].Value;
        }
        string PickColor(IReadOnlyList<ColorOption> swatches) =>
            rng.Next(5) == 0 ? "" : swatches[rng.Next(1, swatches.Count)].Value;

        string[] nonAutoHats = Hats.Where(h => h.Value != Auto).Select(h => h.Value).ToArray();
        string[] nonAutoEars = Ears.Where(e => e.Value != Auto).Select(e => e.Value).ToArray();
        string[] nonAutoOutfits = Outfits.Where(o => o.Value != Auto).Select(o => o.Value).ToArray();

        return new PetAppearance(
            Pick(Bodies),
            rng.Next(6) == 0 ? None : nonAutoEars[rng.Next(nonAutoEars.Length)],
            Pick(Eyes),
            Pick(Mouths),
            Pick(Cheeks),
            rng.Next(3) == 0 ? Pick(Glasses, skipFirstIfRare: true) : None,
            nonAutoHats[rng.Next(nonAutoHats.Length)],
            rng.Next(5) == 0 ? None : nonAutoOutfits[rng.Next(nonAutoOutfits.Length)],
            rng.Next(4) == 0 ? None : Backs.Where(b => b.Value != None).ElementAt(rng.Next(Backs.Count - 1)).Value,
            rng.Next(4) == 0 ? None : Props.Where(p => p.Value != None).ElementAt(rng.Next(Props.Count - 1)).Value,
            Pick(Feet),
            Pick(Patterns),
            Pick(Vibes),
            PickColor(BodySwatches),
            PickColor(AccentSwatches),
            PickColor(DetailSwatches),
            Math.Round(.85 + rng.Next(8) * .05, 2),
            rng.Next(2) == 0 ? Pick(Brows) : None,
            rng.Next(2) == 0 ? Pick(Auras, skipFirstIfRare: true) : None,
            rng.Next(3) == 0 ? Pick(Tails, skipFirstIfRare: true) : None,
            rng.Next(3) == 0 ? Pick(Marks, skipFirstIfRare: true) : None,
            rng.Next(4) == 0 ? Pick(Outlines) : Auto,
            rng.Next(3) == 0 ? PickColor(AccentSwatches) : "",
            rng.Next(2) == 0 ? Pick(Gestures, skipFirstIfRare: true) : None);
    }

    private static string NormalizeFrom(string? value, IReadOnlyList<StyleOption> catalog, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        string normalized = value.Trim().ToLowerInvariant();
        if (normalized == "bow" && catalog == Outfits) return "bowtie";
        return catalog.Any(o => o.Value == normalized) ? normalized : fallback;
    }

    private static IReadOnlyList<ColorOption> BuildSwatches(string defaultLabel, (string Hex, string Name)[] palette)
    {
        var list = new List<ColorOption>(palette.Length + 1)
        {
            new("", defaultLabel, Brushes.Transparent, IsDefault: true)
        };
        foreach (var (hex, name) in palette)
        {
            AppearanceOptions.TryParseHex(hex, out var color);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            list.Add(new ColorOption(hex, name, brush));
        }
        return list;
    }
}
