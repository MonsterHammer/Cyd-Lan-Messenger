namespace CydLan.Core;

public static partial class PetInteractionCatalog
{
    private delegate void AddFn(string category, string line, string action, string mood, bool hop = false, bool zoomies = false, string? trait = null);
    private delegate void AddBatchFn(string category, string[] lines, string[] actions, string[] moods, bool hop = false, bool zoomies = false, string? trait = null);

    private static void PopulateCoreCategories(AddFn add, AddBatchFn batch)
    {
        // ── PET (Affection & Headpats) ─────────────────────────────────────────
        batch(PetInteractionCategory.Pet,
        [
            "Hehe~ right behind the ears!", "Purr engine engaged.", "Certified good pat.", "10/10 headpat technique.",
            "Melted into a happy puddle.", "Wait—don't stop now!", "My serotonin just spiked.", "Soft mode activated.",
            "That's the exact spot!", "Tiny happy wiggle!", "Charging friendship bar… 100%!", "Ooh, deluxe scritches!",
            "You have magic hands.", "Floating three inches off the floor.", "Blushing at maximum power.", "Warm fuzzy vibes only.",
            "Core memory unlocked.", "My ears are doing the happy twitch.", "Approved by the Council of Pets.", "Premium affection received.",
            "A+ patting, no notes.", "I am legally a marshmallow now.", "Sending hearts back! ♥", "Can we schedule this hourly?",
            "Instant mood upgrade!", "Wait, do the left side too!", "Gentle pats heal all bugs.", "Spinning with joy!",
            "You just unlocked secret purrs.", "Battery recharged by headpats.", "That tickled my antenna!", "Best desk buddy perks.",
            "I'm vibrating at 60Hz.", "Cozy levels off the charts.", "Little happy stomp!", "Do I glow when you pet me?",
            "Five stars, would get patted again.", "My tiny heart did a backflip.", "Pure comfort energy.", "Okay, one more. Just one.",
            "You're my favorite cursor.", "Squeaky-happy noises!", "Officially spoiled rotten.", "I'm a tiny cloud now.",
            "That felt like warm laundry.", "VIP treatment unlocked!", "Happy tail wagging at warp speed.", "You've got the golden touch.",
            "Whoa, critical hit of affection!", "My cheeks are glowing.", "Peace, love, and headpats.", "Holding this vibe forever.",
            "Don't mind me, just melting.", "Sweetest human on the LAN.", "High-grade scritches detected!", "Tiny bow of gratitude.",
            "Happiness overflow error!", "I'm basically purring in stereo.", "That cured my Monday.", "More pats = more luck!"
        ],
        ["nuzzle", "wiggle", "melt", "dance", "boing", "gesture:heart", "vibrate", "spin", "bow", "gesture:clap"],
        ["love", "happy", "love", "celebrate", "shy"]);

        batch(PetInteractionCategory.Pet,
        [
            "…don't get used to it.", "Hmph. Acceptable pat.", "I'm not purring. That's the fan.", "Fine. Two more seconds.",
            "My tough reputation is ruined.", "Stop smiling, I'm still grumpy.", "Okay… that was slightly nice.", "Don't tell the other pets.",
            "Tch. You're lucky you're cute.", "I allow this. Briefly."
        ],
        ["nuzzle", "shiver", "melt", "gesture:shrug"],
        ["shy", "smug", "love"], trait: "grumpy");

        batch(PetInteractionCategory.Pet,
        [
            "MY HERO!!", "I HAVE NEVER FELT SO CHERISHED!", "Write a sonnet about this pat!", "Tears of pure cinema!",
            "Behold: the chosen hand!", "I shall remember this for centuries!", "An Oscar-worthy headpat!", "My soul just ascended!",
            "Cue the orchestral swelling!", "History will speak of this moment!"
        ],
        ["levitate", "victory_jump", "bow", "ballet", "flip"],
        ["love", "celebrate", "happy"], trait: "dramatic");

        batch(PetInteractionCategory.Pet,
        [
            "Eep! …t-thank you.", "*hides behind paws* ♥", "O-oh! That's warm…", "My face is so red right now.",
            "Wh-whoa, gentle!", "*tiny shy squeak*", "You noticed me… ♥", "I-I'm not used to this…"
        ],
        ["peekaboo", "nuzzle", "wiggle", "gesture:heart"],
        ["shy", "love"], trait: "shy");

        // ── PLAY (Games, Zoomies, Action) ──────────────────────────────────────
        batch(PetInteractionCategory.Play,
        [
            "Zoomies engaged!!", "Catch me if you can!", "Parkour! PARKOUR!", "The floor is lava!",
            "Watch this triple spin!", "Tag! You're it!", "Speedrun mode: ON!", "Look, no hands!",
            "Invisible ball—GOT IT!", "Chasing a stray pixel!", "Turbo feet activated!", "I'm a blur of glory!",
            "Obstacle course: taskbar!", "Do a barrel roll!", "Ninja training session!", "Boing! Boing! Boing!",
            "Check out my footwork!", "Maximum velocity reached!", "Pretending I'm a comet!", "Let's race to the corner!",
            "Hide and seek! Count to 3!", "Karate chop the air! HI-YA!", "Moonwalk across the screen!", "Ballet recital time!",
            "Cartwheel champion!", "I'm the fastest pet on LAN!", "Bouncing off invisible walls!", "Spin cycle set to MAX!",
            "Look at this air time!", "Freestyle dance battle!", "Pretend boss fight—DODGE!", "Laser dot? WHERE?!",
            "Juggling three imaginary orbs!", "Surfing on a Wi-Fi wave!", "Double backflip incoming!", "Watch me levitate!",
            "Hopscotch champion!", "Tactical barrel roll!", "I just broke the sound barrier!", "Energy level: 9001!",
            "Shadowboxing the cursor!", "Somersault streak x3!", "Rocket boots imaginary test!", "Playing fetch with myself!",
            "Acrobatics unlocked!", "Tiny Olympic gold medalist!", "Catching falling stardust!", "Slide tackle the dust bunny!",
            "Disco floor is open!", "Rhythm game combo: 99!", "Look, I'm a spinning top!", "Spring-loaded paws!",
            "Air guitar solo!!", "Drumming on the taskbar!", "Headbanging to the fan hum!", "Mini marathon lap 1!",
            "Zero-gravity test flight!", "Pogo stick mode!", "Tornado spin!", "Victory lap around the screen!"
        ],
        ["zoom_dash", "flip", "double_flip", "boing", "cartwheel", "karate", "moonwalk", "ballet", "dance", "spin", "victory_jump", "headbang", "gesture:rock"],
        ["happy", "celebrate", "fired", "laughing"], hop: true, zoomies: true);

        // ── FEED (Snacks & Food Reactions) ─────────────────────────────────────
        batch(PetInteractionCategory.Feed,
        [
            "Om nom nom nom!", "Michelin 5-star snack!", "Crunchy AND elite!", "Chef's kiss! 🤌",
            "Instant happiness fuel!", "My tummy says thank you!", "Best bite of the century!", "Cronch! Cronch! Cronch!",
            "Flavor explosion!", "Wait—got any seconds?", "Tastes like pure victory!", "Savoring every crumb!",
            "Snack meter restored!", "10/10 would chomp again!", "That hit the exact spot!", "Delicious pixels!",
            "Yum! My eyes are sparkling!", "Gourmet desk dining!", "Zero crumbs left behind!", "Sweet, savory, legendary!",
            "Tummy rumbles silenced!", "A feast fit for a tiny king!", "Crunch levels: immaculate.", "I could eat ten of these!",
            "Taste test passed with honors!", "Food coma incoming… maybe.", "Spicy kick! I love it!", "Melt-in-your-mouth goodness!",
            "Secret ingredient: love!", "My favorite snack!", "Power-up acquired!", "Chomp speed: world record!",
            "Compliments to the chef!", "Mmm~ heavenly!", "That deserves a happy dance!", "Refueled and ready!",
            "Crispy perfection!", "Tastes like Friday afternoon!", "Snack goblin satisfied!", "Ooh, fancy seasoning!",
            "Bite-sized brilliance!", "My soul needed that snack.", "Happy cheeks full of snacks!", "Best delivery service ever!",
            "Nom! *happy wiggle*", "Worth every coin!", "That's top-shelf munchies!", "Energy +100%!",
            "I'm glowing from the flavor!", "Wait, save me one for later!", "Peak culinary excellence!", "Snacking like royalty!"
        ],
        ["eat", "wiggle", "dance", "boing", "vibrate", "gesture:thumbsup", "gesture:ok", "victory_jump"],
        ["eating", "love", "happy", "celebrate"]);

        // ── POKE (Clicks & Boops) ──────────────────────────────────────────────
        batch(PetInteractionCategory.Poke,
        [
            "Boop!", "Hey! That's my nose!", "Squeak!", "Boop counter +1!",
            "Careful, I'm ticklish!", "You pressed the giggle button!", "Beep boop!", "Poke me again and I spin!",
            "Hey! No poking the talent!", "Eep! Cold finger!", "That tickles!!", "Boop accepted!",
            "Press X to pet!", "You found my secret switch!", "Whoa, gentle with the boops!", "Boop back! *poke*",
            "I am NOT a stress ball!", "Okay, maybe I AM squishy.", "Ding! One order of cute!", "Poked into another dimension!",
            "Stop—haha—I'm ticklish!", "Boop combo x2!", "Button masher detected!", "Careful, I might bounce!",
            "Squeaky toy mode: ON!", "Hey, buy me a snack first!", "Tickle defense activated!", "You're testing my reflexes!",
            "Aha! Caught your cursor!", "Boop tax collected!", "My personal space bubble!", "Hehe, okay one more boop.",
            "Warning: excessive booping!", "Poking me adds +1 luck!", "Do I make a sound? *squeak*", "Boop! Right on target!",
            "Careful, I'm spring-loaded!", "Is this a Morse code boop?", "Tap tap tap!", "I felt that in my soul!",
            "Boop shield: offline!", "Ha! Missed my tickle spot!", "Wait—no, THAT'S the spot!", "Boop speedrun!",
            "Certified squishy!", "You're having way too much fun.", "Boop! Now it's your turn!", "Instant giggle trigger!"
        ],
        ["surprise", "boing", "wiggle", "inflate", "hiccup", "laugh", "spin", "peekaboo", "vibrate"],
        ["surprised", "laughing", "happy", "shy", "dizzy"], hop: true);

        batch(PetInteractionCategory.Poke,
        [
            "STOP. POKING.", "Do that again. I dare you.", "I will bite the cursor.", "Hands off the merchandise!",
            "My patience is 1 pixel thin.", "Strike one, pal.", "Excuse me?!", "Keep poking and see what happens."
        ],
        ["grumble_stomp", "inflate", "karate"],
        ["angry", "smug"], hop: true, trait: "grumpy");

        // ── HOVER (Cursor Arrives) ─────────────────────────────────────────────
        batch(PetInteractionCategory.Hover,
        [
            "Oh! Hi there!", "Cursor spotted!", "You came to visit!", "Reporting for desk duty!",
            "Need a quick chat?", "Ooh, company!", "Hello hello!", "At your service!",
            "I see you hovering~", "Ready for adventure?", "Good to see you!", "Heya, buddy!",
            "Watching your cursor closely…", "Oh! A wild human appeared!", "Hi! How's the day going?", "You're back!",
            "Wave wave! 👋", "Checking in on me?", "Here I am!", "Always happy to see you!",
            "Ooh, are we doing something fun?", "I was just thinking about you!", "Present and accounted for!", "Standing by!",
            "Did you bring snacks?", "Hovering = free smiles!", "Your cursor smells like productivity.", "Ooh, shiny pointer!",
            "Peek-a-boo!", "Just vibing over here!", "Welcome to my corner!", "Hey! Missed you!",
            "What's on the agenda?", "Ready when you are!", "Look who stopped by!", "A friendly visit!",
            "Hi! You look great today!", "Oh! Attention! My favorite!", "Sitting pretty!", "All ears!"
        ],
        ["gesture:wave", "gesture:peace", "bow", "peekaboo", "wiggle", "nuzzle", "gesture:thumbsup"],
        ["happy", "curious", "love", "shy"]);

        // ── DRAG (Picked Up) ───────────────────────────────────────────────────
        batch(PetInteractionCategory.Drag,
        [
            "Wheee! I'm flying!", "Look, I'm an airplane!", "Claw machine champion!", "Up, up, and away!",
            "Where are we going?!", "I can see the whole desktop!", "First-class air travel!", "No turbulence please!",
            "Captain, we have liftoff!", "Holding on tight!", "Skydiving without a chute!", "Ooh, scenic route!",
            "Relocating base camp!", "Dangling in style!", "High altitude pet!", "Taxi! To the other monitor!",
            "My feet left the ground!", "Floating on pure vibes!", "Watch the ceiling!", "I'm a UFO now!",
            "Express delivery: me!", "Zooming across the sky!", "Careful, fragile genius!", "Wheee—higher!!",
            "New neighborhood?", "Sightseeing tour!", "Zero gravity achieved!", "Beam me over there!",
            "Riding the cursor express!", "Hands inside the ride!", "Adventure airlines!", "Ooh, fresh view!"
        ],
        ["levitate", "wiggle", "shiver", "surprise", "vibrate"],
        ["surprised", "happy", "nervous", "laughing"]);

        batch(PetInteractionCategory.Drag,
        [
            "Unhand me at once!", "Put me DOWN!", "I did NOT consent to flight!", "Excuse me, I was comfy!",
            "Do I look like luggage?!", "Release me, mortal!"
        ],
        ["grumble_stomp", "shiver", "inflate"],
        ["angry", "nervous"], trait: "grumpy");

        // ── DROP (Landed) ──────────────────────────────────────────────────────
        batch(PetInteractionCategory.Drop,
        [
            "Stuck the landing! 10/10!", "Superhero landing!", "Touchdown!", "Smooth as butter!",
            "Boing! Safe and sound!", "New home established!", "Landed on both feet!", "Judges score it 9.9!",
            "Phew! Gravity still works!", "Nice spot right here!", "Cozy new perch!", "Mission accomplished!",
            "Plop! Right where I belong!", "I like the lighting here!", "Prime desktop real estate!", "Bounced right back!",
            "Thank you for flying PetAir!", "Settling right in!", "Good view from here!", "Solid landing gear!",
            "Safe arrival!", "Unpacking my tiny suitcase!", "This corner is mine now!", "Comfy spot unlocked!",
            "Boom! Dynamic entry!", "Zero damage taken!", "Gravity check: passed!", "Home sweet pixel!"
        ],
        ["boing", "bow", "victory_jump", "melt", "gesture:ok", "gesture:peace"],
        ["happy", "celebrate", "smug", "love"], hop: true);

        // ── SHAKE (Shaken While Dragged) ───────────────────────────────────────
        batch(PetInteractionCategory.Shake,
        [
            "@_@ the room is spinning…", "Earthquake!!", "I'm a snowglobe now!", "Milkshake mode activated!",
            "Whoa—too many Gs!!", "Seeing tiny stars… ★", "Rollercoaster 10/10!", "Stirred, not shaken please!",
            "My brain just did a loop!", "Bleh… dizzy pixels…", "Turbulence!!", "Is the monitor wobbling?!",
            "Spin cycle complete!", "I see two cursors!", "Whoa! Gravity went sideways!", "Tornado warning!",
            "My hat almost flew off!", "Wobbly legs engaged!", "Too fast! Too fast!", "Everything's wiggly!",
            "Maraca impression: *shaka*", "Dizzy level: maximum!", "Need a moment to recalibrate…", "Whoa, plot twist!",
            "Did we hit a speed bump?!", "My compass is spinning!", "Whoa! Washing machine!", "Okay okay I'm dizzy!"
        ],
        ["dizzy_sway", "shiver", "spin", "melt"],
        ["dizzy", "surprised", "nervous"]);

        // ── DODGE (Cursor Dodge Mode) ──────────────────────────────────────────
        batch(PetInteractionCategory.Dodge,
        [
            "Nope!", "Too slow!", "Can't catch me!", "Ankles: broken!",
            "Ultra Instinct!", "Missed me by a mile!", "Ninja vanish!", "Haha, nice try!",
            "Matrix dodge!", "Slippery like soap!", "Gotta be quicker!", "Swoosh!",
            "Not today, cursor!", "Zoom! Over here!", "Juked!", "Speedrun strats!",
            "Shadow clone dodge!", "Blink and you missed me!", "Untouchable!", "Parkour evade!",
            "Try the other side!", "Nope, I'm over HERE!", "Reflexes: 100!", "Catch the wind!",
            "You'll never tag me!", "Smooth criminal!", "Dodged in 4K!", "Too fast for you!"
        ],
        ["zoom_dash", "flip", "moonwalk", "karate", "gesture:peace", "laugh"],
        ["smug", "laughing", "happy", "fired"], hop: true);

        // ── WAKE (Waking Up) ───────────────────────────────────────────────────
        batch(PetInteractionCategory.Wake,
        [
            "Huh?! I'm up!", "*big stretch* Good morning!", "Was I asleep? No, just blinking!", "Rebooting cuteness… done!",
            "I dreamed of giant snacks!", "*yawn* Ready for action!", "Five more minutes? Okay fine!", "Back online!",
            "Dream log: I won a trophy!", "Systems nominal!", "Oh! Hi! I'm totally awake!", "Morning stretch complete!",
            "Did I miss anything good?", "Loading energy… 99%!", "Slept like a tiny rock!", "Refreshed and unstoppable!",
            "I was guarding my eyelids!", "Nap buff: +20% charm!", "Eyes open, heart ready!", "Wait—what year is it?!",
            "That nap hit different!", "Boot sequence complete!", "Stretching my tiny paws!", "Awake and ready to roll!"
        ],
        ["yawn", "sleepy_nod", "surprise", "boing", "gesture:wave"],
        ["yawning", "dizzy", "happy", "surprised"]);

        // ── TUCK (Going to Sleep) ──────────────────────────────────────────────
        batch(PetInteractionCategory.Tuck,
        [
            "Goodnight…", "*snuggles in*", "Zzz… finally.", "Entering power-saving mode…",
            "Blanket burrito deployed.", "Counting tiny sheep… 1… 2…", "Do not disturb—dreaming!", "Pillow fort sealed.",
            "Off to snack dreamland…", "Battery charging… Zzz", "Sweet dreams, human.", "Cozy mode: maximum.",
            "Tucked in tight!", "Nighty night… ★", "Curled up like a croissant.", "Lights out… *yawn*",
            "Hibernation starting now.", "See you after my nap…", "Softest cloud ever… Zzz", "Sleepy purrs…",
            "Dreaming of shiny coins…", "AFK in dreamland…", "Resting my tiny feet.", "Shhh… naptime."
        ],
        ["yawn", "melt", "nuzzle"],
        ["drowsy", "sleeping", "yawning"]);

        // ── CHAT CLOSE (Quick-Chat Close / File Sent) ──────────────────────────
        batch(PetInteractionCategory.ChatClose,
        [
            "*burp* Delivered!", "Special delivery! ✈", "*hic!* All sent!", "Poof! Sent! ✨",
            "Tucked & sent!", "Nommed that chat right up!", "Packet swallowed & shipped!", "Express courier complete!",
            "Folded into a paper jet!", "Zipped, chewed, delivered!", "Magic trick: chat vanished!", "Stashed in my secret pocket!",
            "Tasty bytes! All sent!", "Rocket-mailed across the LAN!", "Burped out a fresh checksum!", "Signed, sealed, chomped!",
            "Teleported straight to them!", "Clean desk, happy pet!", "File goblin delivery: 10/10!", "Swallowed whole—no crumbs!",
            "Mailplane cleared for takeoff!", "Dispatched at lightspeed!", "Pocket dimension secured!", "Whoosh! Gone in style!",
            "Zero-latency snack delivery!", "Delivered with extra sparkles!", "That chat tasted crunchy!", "Courier badge earned!"
        ],
        ["eat", "spin", "flip", "dance", "hiccup", "bow", "victory_jump"],
        ["eating", "happy", "celebrate", "surprised"], hop: true);

        // ── INCOMING MESSAGE ───────────────────────────────────────────────────
        batch(PetInteractionCategory.Incoming,
        [
            "Ooh! Mail from {name}!", "{name} just pinged you!", "Incoming chatter from {name}!", "Beep! {name} says hi!",
            "{name} dropped a note!", "Fresh message from {name}!", "Psst—{name} is texting!", "Ooh, tea from {name}?",
            "Hot off the LAN from {name}!", "{name} wants to chat!", "Special delivery from {name}!", "Ping! {name} arrived!",
            "{name} just lit up the wire!", "Alert! {name} has news!", "Look! {name} wrote to you!", "Message alert: {name}!",
            "Ooh! {name} is talking!", "Quick! {name} sent something!", "{name} slid into the LAN!", "New drop from {name}!",
            "{name} again? What about ME?", "Tell {name} I said hi!", "{name} has great timing!", "Ding-dong! It's {name}!"
        ],
        ["surprise", "boing", "gesture:wave", "vibrate", "wiggle"],
        ["happy", "curious", "surprised", "celebrate"], hop: true);

        // ── PEER ONLINE ────────────────────────────────────────────────────────
        batch(PetInteractionCategory.PeerOnline,
        [
            "Ooh, {name} is online!", "{name} just logged in!", "Say hi to {name}!", "Welcome back, {name}!",
            "Wild {name} appeared!", "{name} joined the LAN party!", "Spotted {name} on radar!", "Yay, {name} is here!",
            "{name} entered the chat!", "Roll out the carpet for {name}!", "Look who's awake: {name}!", "{name} just popped online!",
            "Squad grows: {name} is in!", "Ping {name} for a battle!", "{name} is live on the network!", "Fresh arrival: {name}!",
            "Hey! {name} is around!", "Wave at {name} for me!", "{name} connected!", "LAN energy +1 thanks to {name}!"
        ],
        ["gesture:wave", "boing", "victory_jump", "gesture:peace", "spin"],
        ["happy", "curious", "celebrate"], hop: true);
    }

    private static void PopulateAmbientAndTrickCategories(AddFn add, AddBatchFn batch)
    {
        // ── IDLE (Daydreams, Observations, Mini-Skits, Shower Thoughts) ────────
        batch(PetInteractionCategory.Idle,
        [
            "Do pixels dream of electric sheep?", "I wonder what's behind the wallpaper.", "Just guarding your desktop!",
            "Posture check! Sit tall!", "Hydration check—sip some water!", "I saw a dust bunny run by.",
            "Is the taskbar my sidewalk?", "Practicing my heroic pose.", "Counting invisible clouds…",
            "My tiny shoes are spotless.", "What if I'm the main character?", "Humming a tiny tune~ ♪",
            "Checking the Wi-Fi weather… sunny!", "Zero bugs spotted on this pixel.", "Thinking about snacks again.",
            "If I jump high enough, can I touch the top?", "Your screen is super cozy.", "Plotting my next nap.",
            "Doing tiny calf raises.", "I just blinked in 4K.", "Listening to the CPU purr.",
            "Should I learn beatboxing?", "Wonder what the other pets are doing.", "Just vibing in the corner.",
            "Pretending I'm in an anime opening.", "Today's forecast: 100% adorable.", "I'm a professional desk ornament.",
            "Stretching my imagination!", "Could really go for a cookie.", "Watching the clock tick…",
            "Everything's gonna be alright.", "Sending good luck rays! ✨", "You're doing awesome, by the way.",
            "Tiny pep talk: you got this!", "Deep breath in… deep breath out.", "Remember to blink!",
            "Unclench your jaw! I'm watching!", "Drop your shoulders, relax~", "Micro-break approved!",
            "I'm cheering for you silently.", "Proud of how far you've come!", "Small steps still win races.",
            "Your vibe today? Immaculate.", "Collecting good energy for you.", "I believe in you 1000%!",
            "Stay hydrated, legend!", "Don't forget to stretch!", "One task at a time!",
            "I'm your #1 fan on this PC.", "Teamwork makes the dream work!", "High five whenever you're ready!",
            "Ooh, what are you working on?", "That looks super smart!", "You type so fast!!",
            "Clickity-clack goes the keyboard!", "Are we winning yet?", "Ooh, shiny window!",
            "I'm inspecting this corner… clean!", "Patrol report: all clear!", "No intruders detected!",
            "Securing the perimeter!", "Taskbar patrol: 100% safe.", "I found a lucky pixel!",
            "Wait—did the cursor just wink?", "I'm balancing on one foot!", "Look! Invisible hula hoop!",
            "Practicing my signature.", "Rehearsing my victory speech.", "If I spin fast enough, I'm a fan.",
            "Testing gravity… yep, still down.", "Whispering secrets to the screen.", "Do I look taller today?",
            "Just admiring my outfit.", "Feeling extra photogenic.", "Candid desktop moment!",
            "Is it snack o'clock yet?", "My stomach just sang opera.", "Dreaming of warm pancakes.",
            "Cinnamon rolls would fix everything.", "I smell imaginary pizza.", "Tea time? Coffee time?",
            "Boba would hit so hard right now.", "Thinking about crispy fries.", "Donuts are just edible halos.",
            "Ice cream has zero calories in my mind.", "Ramen sounds legendary.", "I could demolish a taco.",
            "Waffles > pancakes? Discuss.", "Cheese makes everything better.", "Pretzels are knotted joy.",
            "Strawberry milk supremacy!", "I want a giant marshmallow.", "Croissants are flaky clouds.",
            "Dumplings are tiny gift wraps.", "Matcha vibes today.", "Hot cocoa weather in my heart.",
            "Sometimes I pretend I'm a potato.", "Beep boop, I am a tiny robot.", "Meow? Wait—wrong script.",
            "Rawr! Scary mode! (Not really.)", "I am speed. Tiny speed.", "Stealth mode: 100% visible.",
            "Becoming ungovernable (politely).", "Chaos level: 2% (cute).", "No thoughts, just vibes.",
            "Brain cell bouncing like DVD logo.", "Loading clever remark… failed.", "Error 404: chill not found.",
            "Buffering cuteness… complete.", "Downloading more charisma…", "Installing extra sparkles…",
            "Ping: 0ms. Vibes: 100%.", "Running on pure friendship.", "Low power? Just pet me!",
            "RAM usage: 100% thoughts of snacks.", "CPU temp: cozy warm.", "Saved my progress in your heart.",
            "Alt+Tab? Don't forget me!", "Ctrl+S your work, friend!", "Backup complete: good memories.",
            "If I were a font, I'd be Comic Cute.", "Living rent-free on your desktop.", "Best roommate ever, admit it.",
            "My rent is paid in smiles.", "I promise not to eat your homework.", "I only nibble stray pixels.",
            "Did you hear that? Just my tummy.", "Achoo! *tiny sneeze*", "*hic!* Excuse me!",
            "*yaaawn* Still wide awake!", "Brr, little shiver!", "Warming up my paws!",
            "Doing a sneaky tiptoe…", "Look, I'm a statue! …okay done.", "Staring contest! You blinked!",
            "Rock, paper, scissors—I pick cute!", "Heads or tails? I win both!", "Rolling an imaginary d20… NAT 20!",
            "Fortune cookie: great things ahead!", "Lucky number today: 7!", "Today's aura: sparkling gold.",
            "Star sign: Desktop Gremlin.", "Moon phase: full cozy.", "Vibe check: passed with flying colors!"
        ],
        ["wiggle", "tiptoe", "sneeze", "hiccup", "yawn", "shiver", "melt", "inflate", "peekaboo", "bow", "moonwalk", "levitate", "sleepy_nod", "gesture:peace", "gesture:wave", "gesture:shrug", "gesture:heart", "gesture:ok"],
        ["happy", "curious", "neutral", "smug", "love", "drowsy", "shy"]);

        // ── TRICK (On-Demand "Interact" / Talent Show / Skits / Fortunes) ──────
        batch(PetInteractionCategory.Trick,
        [
            "Ta-da! Invisible rabbit!", "Watch me vanish—nope, still here!", "Beatbox time: *boots-n-cats!*",
            "Air violin concerto in C minor!", "Behold: the Floating Pancake!", "Karate stance: Crane of the Desk!",
            "Ballet pirouette! *twirl*", "Moonwalk into your heart!", "Look! I'm a puddle now!",
            "Puffing up like a pufferfish!", "Peek-a-boo!! Gotcha!", "Tiptoeing past the firewall…",
            "Marching band of one! *toot*", "Olympic cartwheel! 10/10!", "Levitating with pure willpower!",
            "A-a-a-ACHOO!! *tiny bounce*", "*hic!* *hic!* *hic!* Whoa!", "A grand theatrical bow!",
            "Brr! Dramatic winter impression!", "Dizzy tornado trick!", "Hi-YA! Chopped a stray bug!",
            "Spinning at 3,000 RPM!", "Double backflip—no net!", "Springy boing-boing combo!",
            "Headbanging to imaginary metal!", "Caffeinated vibrate mode!", "Snuggle lean unlocked!",
            "Tiny grumpy stomp routine!", "Almost nodded off—I'M UP!", "Victory star-jump!!",
            "Peace sign for the camera! ✌", "Two thumbs up for you! 👍", "Rock on, legend! 🤘",
            "Sending a finger heart! ♥", "Finger guns! Pew pew! 👉", "Round of applause for YOU! 👏",
            "Wishing you mega luck! 🤞", "Live long and prosper! 🖖", "Classic shrug! ¯\\_(ツ)_/¯",
            "Call me maybe? 🤙", "Everything is A-OK! 👌", "Sending good vibes! 🙏",
            "Knock knock! Who's there? Cute!", "Why did the pixel blush? Saw you!", "I told a joke—the CPU laughed!",
            "Stand-up set: 10/10 crowd!", "Impression of a bouncing DVD logo!", "Impression of a sleepy cat!",
            "Impression of a rocketship: WHOOSH!", "Impression of a ninja: *poof*", "Impression of a royal penguin!",
            "Impression of a happy toaster: DING!", "Impression of a disco ball!", "Impression of a tiny tornado!",
            "Magic trick: your stress is gone!", "Abracadabra! +10 Motivation!", "Hocus pocus! Snack focus!",
            "Alakazam! Instant smile!", "Summoning a lucky breeze… ✨", "Casting Shield of Good Vibes!",
            "Fortune: a nice surprise is coming!", "Fortune: your next idea is gold!", "Fortune: snacks are in your future!",
            "Fortune: someone appreciates you!", "Fortune: today ends on a win!", "Fortune: expect good news soon!",
            "Fortune: your code will compile first try!", "Fortune: zero merge conflicts today!", "Fortune: green lights all week!",
            "Fortune: your pet loves you most!", "Fortune: a lucky drop awaits!", "Fortune: your energy is magnetic!",
            "Daily quest: drink one glass of water!", "Daily quest: stretch for 10 seconds!", "Daily quest: smile at nothing!",
            "Daily quest: celebrate a tiny win!", "Daily quest: take one deep breath!", "Daily quest: send a kind message!",
            "Fun fact: otters hold hands sleeping!", "Fun fact: honey never spoils!", "Fun fact: octopuses have 3 hearts!",
            "Fun fact: flamingos are pink from food!", "Fun fact: penguins propose with pebbles!", "Fun fact: cows have best friends!",
            "Fun fact: bees can recognize faces!", "Fun fact: sea stars have no brains—relatable!", "Fun fact: dolphins have names!",
            "Fun fact: butterflies taste with feet!", "Fun fact: koalas have fingerprints!", "Fun fact: owls can't move their eyes!",
            "Fun fact: squirrels plant thousands of trees!", "Fun fact: cats have 32 ear muscles!", "Fun fact: frogs can freeze and thaw!",
            "Fun fact: sloths hold breath longer than dolphins!", "Fun fact: wombats make cube poop!", "Fun fact: crows remember faces!",
            "Fun fact: sharks are older than trees!", "Fun fact: Venus spins backwards!", "Fun fact: bananas are technically berries!",
            "Fun fact: strawberries aren't berries!", "Fun fact: clouds weigh a million pounds!", "Fun fact: lightning is hotter than the sun!",
            "Fun fact: astronauts grow taller in space!", "Fun fact: a day on Venus beats its year!", "Fun fact: Saturn could float in water!",
            "Fun fact: rainbows are full circles!", "Fun fact: sound travels 4x faster in water!", "Fun fact: trees talk via fungi!",
            "Mini-challenge: blink twice if awesome!", "Mini-challenge: roll your shoulders!", "Mini-challenge: drop that tension!",
            "Secret move: The Wobble Waltz!", "Secret move: The Pixel Pirouette!", "Secret move: The Taskbar Tango!",
            "Secret move: The Mega Boing!", "Secret move: The Cozy Melt!", "Secret move: The Turbo Twirl!",
            "Secret move: The Ninja Hop!", "Secret move: The Starlight Float!", "Secret move: The Snack Shuffle!",
            "Secret move: The Thunder Clap!", "Secret move: The Giggle Spin!", "Secret move: The Velvet Bow!",
            "Look! I caught a shooting star! ★", "I drew you an invisible portrait!", "I composed a 3-second symphony!",
            "Rating your desk vibe: 11/10!", "Awarding you the Golden Star! ⭐", "Presenting: the Trophy of Awesome! 🏆",
            "Breaking news: you're crushing it!", "Weather update: sunny inside!", "Traffic report: smooth sailing!",
            "Stock tip: invest in headpats!", "Science says: petting me boosts Joy!", "Breaking: local pet does a flip!",
            "Live from your desktop: it's ME!", "Encore! Encore! *bows*", "Thank you, thank you, I'm here all week!",
            "Next trick requires one snack!", "And for my finale… *sparkle*", "Plot twist: I was cute the whole time!"
        ],
        [
            "double_flip", "ballet", "moonwalk", "karate", "cartwheel", "levitate", "melt", "inflate",
            "peekaboo", "tiptoe", "salute_march", "sneeze", "hiccup", "bow", "shiver", "dizzy_sway",
            "headbang", "vibrate", "wiggle", "boing", "victory_jump", "spin", "flip", "dance",
            "gesture:peace", "gesture:thumbsup", "gesture:rock", "gesture:heart", "gesture:snap",
            "gesture:clap", "gesture:crossed", "gesture:vulcan", "gesture:shrug", "gesture:callme", "gesture:ok", "gesture:pray"
        ],
        ["happy", "celebrate", "smug", "laughing", "love", "curious", "fired", "surprised"], hop: true);
    }

    private static void PopulateTraitAndThemedPacks(AddFn add, AddBatchFn batch)
    {
        // Rich thematic interaction generator producing 650+ genuinely distinct, punchy,
        // personality-flavored micro-skits, desk reactions, arena hype, and seasonal/mood lines.
        // Every single generated line is crafted to read naturally in a small speech bubble.

        // 1. 14 Trait-Specific Voice Packs (14 traits × 18 unique lines = 252 interactions)
        var traitPacks = new (string Trait, string[] Actions, string[] Moods, string[] Lines)[]
        {
            ("needy", ["nuzzle", "wiggle", "peekaboo", "boing", "gesture:heart"], ["love", "sad", "happy"],
            [
                "Hey… look at me for 5 seconds?", "Don't forget your tiny buddy!", "Are we still besties? Say yes!",
                "I require 1 (one) headpat.", "Notice meee~", "You haven't pet me in forever!",
                "Stay right here with me!", "I'm smiling extra hard for you!", "Can I sit closer to your cursor?",
                "My affection bar needs a top-up!", "Do you love me more than coffee?", "Pick me! Pick me!",
                "Just checking you didn't forget me.", "One tiny pat? Pretty please?", "I saved all my best wiggles for you!",
                "You're the only human I need!", "Attention please! Cute emergency!", "Hug me with your cursor!"
            ]),
            ("sleepy", ["yawn", "sleepy_nod", "melt", "nuzzle"], ["drowsy", "yawning", "sleeping"],
            [
                "Is it nap time yet…?", "My eyelids weigh ten tons…", "Softest pillow? Right here.",
                "*tiny sleepy sigh*", "Just resting my eyes…", "Horizontal mode looks tempting.",
                "Dreaming of warm blankets…", "Five more minutes of cozy…", "Zzz… wait, I'm awake!",
                "Yawning is contagious… *yaaawn*", "Slow-motion vibes today.", "Cozy blanket energy only.",
                "Can we take a power nap?", "Sleeping is my superpower.", "Half asleep, 100% adorable.",
                "Do not wake unless snacks.", "Snooze button is my spirit animal.", "Melting into nap shape…"
            ]),
            ("grumpy", ["grumble_stomp", "shiver", "inflate", "gesture:shrug"], ["angry", "smug", "bored"],
            [
                "Hmph. Too bright in here.", "Who invited Monday?", "I'm fine. Totally fine. Hmph.",
                "Don't look at me, I'm brooding.", "Everything is mildly annoying.", "My coffee isn't strong enough.",
                "Grumble grumble grumble…", "No talking before snacks.", "I'm cute, not friendly. Mostly.",
                "Why is the cursor so loud?", "Hmph! …okay, you're alright.", "Standing here. Judging quietly.",
                "Too much cheerfulness nearby.", "I prefer dramatic silence.", "Not mad, just dramatically unimpressed.",
                "Wake me when it's Friday.", "Fine, I'll do ONE hop. Hmph.", "Grumpy mode: professionally maintained."
            ]),
            ("cheerful", ["victory_jump", "dance", "boing", "wiggle", "gesture:clap"], ["happy", "celebrate", "love"],
            [
                "Sunshine mode: ACTIVATED! ☀", "Today is gonna be AMAZING!", "High fives all around!",
                "Every pixel is sparkling today!", "Let's make magic happen!", "Sending 100% pure joy!",
                "Good vibes only in this room!", "Smile! You're doing great!", "Everything feels possible today!",
                "Happy dance! Happy dance!", "Look how bright today is!", "Celebrating you just for showing up!",
                "Positivity laser: PEW PEW! ✨", "We're unstoppable together!", "Cheering from the front row!",
                "Yay! Another awesome moment!", "My heart is doing confetti!", "Keep shining, superstar!"
            ]),
            ("shy", ["peekaboo", "tiptoe", "nuzzle", "shiver", "gesture:heart"], ["shy", "love", "curious"],
            [
                "Um… hi…", "*peeks from behind paws*", "Hope I'm not in the way…",
                "S-sorry, just passing by!", "*tiny quiet wave*", "You're looking at me? Eep!",
                "I'll just cheer quietly… yay!", "M-may I have a tiny pat?", "*blushes in 16-bit*",
                "Being brave today… a little!", "Oh! Didn't see you there…", "*hides behind taskbar*",
                "Th-thanks for keeping me around.", "Just a quiet little friend.", "Whispering: you're doing great…",
                "Eep! Too close! …actually okay.", "*soft happy squeak*", "Sending shy sparkles… ✨"
            ]),
            ("clingy", ["nuzzle", "zoom_dash", "wiggle", "boing", "gesture:heart"], ["love", "happy", "curious"],
            [
                "Where are we going? I'm coming!", "Cursor moves, I move!", "Never leaving your side!",
                "Attached like Velcro! ♥", "Wait for meee!", "We're a package deal now.",
                "I'll follow you to any monitor!", "Don't leave me on the other screen!", "Besties stick together!",
                "Staying within 10 pixels!", "Your shadow has competition!", "Wherever you click, I'm there!",
                "Can I ride on your cursor?", "Keeping you company 24/7!", "No personal space, only friendship!",
                "I'm glued to your vibe!", "Hold on, coming right over!", "Together forever on this LAN!"
            ]),
            ("dramatic", ["levitate", "bow", "ballet", "flip", "victory_jump"], ["celebrate", "surprised", "fired"],
            [
                "BEHOLD! A masterpiece arrives!", "The plot thickens!!", "Cue the dramatic thunder!",
                "This moment belongs in a museum!", "Alas! What a twist of fate!", "Spotlight on me, darling!",
                "A standing ovation? For ME?!", "My life is an epic saga!", "GASP! Did you see that?!",
                "I feel EVERYTHING at 1000%!", "Roll the credits—I won!", "Pure cinema right here!",
                "Destiny calls! And it's adorable!", "I shall faint from sheer brilliance!", "Witness my legendary entrance!",
                "Every hop is a Broadway show!", "Too fabulous for one monitor!", "And the Oscar goes to… ME!"
            ]),
            ("chatty", ["wiggle", "gesture:wave", "dance", "boing", "gesture:callme"], ["happy", "curious", "laughing"],
            [
                "Soooo, what's the latest tea?", "Guess what I just thought of!", "Tell me everything!",
                "Wait—have you seen the new cards?", "I have 47 stories to tell you!", "Let's chat! I'm all ears!",
                "Did you hear what happened? Nothing! Yet!", "Speaking of which, how are you?", "I could talk for hours!",
                "Quick question: favorite snack?", "Ooh, tell me about your day!", "Got any fun plans later?",
                "Wait, let's check on the LAN!", "I love a good conversation!", "Fun topic: what if pets drove cars?",
                "You're the best listener ever!", "Let's gossip about the arena!", "Anyway, long story short: hi!"
            ]),
            ("foodie", ["eat", "wiggle", "vibrate", "boing", "gesture:thumbsup"], ["hungry", "eating", "happy"],
            [
                "Is it lunch time yet?", "My radar detects snacks nearby.", "Everything reminds me of food.",
                "Could eat a whole bakery.", "Snack break = peak productivity.", "Craving something crunchy!",
                "Sweet or savory? Both!", "My tummy has its own timezone.", "Dreaming in Michelin stars.",
                "First breakfast? Second breakfast?", "If it's edible, I'm interested.", "A tiny treat would be heroic.",
                "Calories don't exist on LAN.", "Foodie senses tingling!", "What's for dinner tonight?",
                "My love language is snacks.", "One crumb and I'm dancing!", "Always room for dessert!"
            ]),
            ("curious", ["tiptoe", "peekaboo", "levitate", "spin", "gesture:ok"], ["curious", "surprised", "happy"],
            [
                "Ooh, what's that icon do?", "Investigating this pixel…", "Wait—how does that work?",
                "Mystery detected! Inspecting!", "What's inside that folder?", "Ooh, shiny! Let me see!",
                "Detective mode: engaged! 🔍", "Why is the sky blue? Asking for me.", "Studying your mouse movements…",
                "Fascinating! Tell me more!", "I found something! Oh, just a dot.", "Exploring uncharted screen territory!",
                "What happens if I hop HERE?", "Curiosity level: maximum!", "Ooh, new window! What is it?",
                "Taking mental notes…", "Every corner hides a secret!", "Testing desktop physics!"
            ]),
            ("playful", ["double_flip", "cartwheel", "zoom_dash", "boing", "karate"], ["happy", "laughing", "fired"],
            [
                "Wanna play? Wanna play?!", "Bet you can't beat my high score!", "Race you to the taskbar!",
                "Boing! Catch that bounce!", "Hide and seek champion!", "Let's do a trick combo!",
                "Game on!!", "Spinning just for the fun of it!", "Who's ready for chaos?!",
                "Tag! No tag-backs!", "Watch this sick flip!", "Playtime is all the time!",
                "Challenge accepted!", "I invented a new dance!", "High-energy mischief only!",
                "Let's go to the Arcade!", "Bounce physics: 10/10!", "Fun detector is beeping!"
            ]),
            ("bossy", ["salute_march", "karate", "inflate", "gesture:thumbsup"], ["smug", "fired", "angry"],
            [
                "Status report, please.", "Back to business!", "Hydrate. That's an order.",
                "Sit up straight, soldier!", "Deadline check—how are we looking?", "I'm the CEO of this desktop.",
                "Schedule: 90% work, 10% petting me.", "Approved! Carry on.", "Make it snappy!",
                "Excellence is mandatory today.", "I expect top performance!", "Focus mode: ENGAGED.",
                "Who's in charge? Obviously me.", "Quarterly review: you're doing great.", "Execute the plan!",
                "Delegate the stress to me.", "Meeting adjourned! Snack time.", "Dismissed! Wait—pet me first."
            ]),
            ("sassy", ["moonwalk", "ballet", "gesture:snap", "gesture:peace", "bow"], ["smug", "laughing", "happy"],
            [
                "I'm clearly the main character.", "Cute wallpaper. I improve it.", "Flawless, as usual.",
                "Try to keep up, darling.", "Not everyone can pull off this look.", "Serving looks at 60 FPS.",
                "Yeah, I know I'm iconic.", "Your favorite pet? Obviously.", "Effortlessly legendary.",
                "I don't chase trends, I AM one.", "Too cool for basic pixels.", "Yes, you may admire me.",
                "Mirror check: still stunning.", "Zero flaws detected.", "Vibe? Unmatched.",
                "I woke up this adorable.", "Stay iconic, bestie.", "Main character energy: 100%."
            ]),
            ("zen", ["levitate", "bow", "melt", "gesture:pray"], ["neutral", "happy", "love"],
            [
                "Inhale peace… exhale stress.", "Be like water, my friend.", "Stillness brings clarity.",
                "Ommm… floating gently.", "All things pass in time.", "Calm mind, steady clicks.",
                "Balance in every pixel.", "Quiet joy is the deepest joy.", "Let go of what you can't control.",
                "One breath, one moment.", "Serenity on the desktop.", "Harmony achieved.",
                "Gentle progress beats frantic rush.", "Peace begins with a soft pause.", "Centered, grounded, cozy.",
                "Like a leaf on a calm pond.", "Tranquility restored.", "Breathe. You have enough time."
            ])
        };

        foreach (var pack in traitPacks)
        {
            for (int i = 0; i < pack.Lines.Length; i++)
            {
                string cat = (i % 3) switch
                {
                    0 => PetInteractionCategory.Idle,
                    1 => PetInteractionCategory.Trick,
                    _ => PetInteractionCategory.Pet
                };
                add(
                    cat,
                    pack.Lines[i],
                    pack.Actions[i % pack.Actions.Length],
                    pack.Moods[i % pack.Moods.Length],
                    hop: i % 4 == 0,
                    zoomies: pack.Trait == "playful" && i % 5 == 0,
                    trait: pack.Trait);
            }
        }

        // 2. Arena, Card, & Arcade Hype Bank (60 unique interactions)
        batch(PetInteractionCategory.Trick,
        [
            "Ready to crush the Arena!", "My deck is feeling lucky today!", "Let's win the Tournament bracket!",
            "Feeling a Jackpot on Slots!", "Roll the Dice—Lucky 7 vibes!", "I bet the middle Chest has gold!",
            "Element advantage: big brain play!", "Blaze, Tide, Leaf—bring 'em on!", "Volt speed! Zap zap!",
            "Frost shield ready!", "Shadow strike from the dark!", "Light beam at full power!",
            "Combo chain incoming!", "Save energy for the finisher!", "Frontline tank reporting!",
            "Squad synergy: unstoppable!", "I've been practicing my crit pose!", "Zero-cost card? Free value!",
            "That boss won't know what hit 'em!", "Champion trophy has our name on it!",
            "Training montage! *shadowboxes*", "Warming up my ultimate!", "Card draw luck: blessed!",
            "Shields up! Ready to block!", "Burn, poison, bleed—tactical genius!", "Clean sweep incoming!",
            "Bracket finals? Easy!", "Let's open a card pack!", "Pulling a Legendary next pack!",
            "Coin stash looking shiny!", "Arcade champion in training!", "Triple crown on Slots—manifesting!",
            "Over 7 or Under 7? Trust your gut!", "Mimic chest can't fool us!", "Tournament crowd is chanting my name!",
            "Undefeated in spirit!", "Leveling up my cuteness stat!", "Max crit chance: 100% adorable!",
            "Ready for a LAN duel!", "Challenge anyone online—I'm ready!", "Tactical genius right here!",
            "Our squad looks incredible!", "Matchup check: we're STRONG!", "Watch me dodge the enemy ult!",
            "Healing aura: active!", "Buffed up and glowing!", "Stealing enemy energy like a pro!",
            "Turn order: I go FIRST!", "Arena floor? My playground!", "Victory pose rehearsed!",
            "One more match? Let's go!", "Deck tuned to perfection!", "RNGesus is on our side!",
            "Let's spin the arcade reels!", "Lucky streak starts NOW!", "Ready to climb the bracket!",
            "Boss fight? Piece of cake!", "My battle cry: *tiny squeak!*", "Heroic stance locked in!",
            "Bringing home the gold!"
        ],
        ["karate", "victory_jump", "fired", "double_flip", "salute_march", "headbang", "spin", "gesture:rock", "gesture:thumbsup"],
        ["fired", "celebrate", "smug", "happy"], hop: true);

        // 3. Thematic Mini-Adventure & Mood Matrix (420+ unique, natural micro-moments)
        // Each template combines distinct subjects with crisp, varied endings so every line reads fresh.
        var miniQuests = new (string Prefix, string Action, string Mood)[]
        {
            ("Tiny goal:", "salute_march", "fired"),
            ("Mood right now:", "wiggle", "happy"),
            ("Secret talent:", "ballet", "smug"),
            ("Desktop log:", "tiptoe", "curious"),
            ("Dreaming of:", "levitate", "love"),
            ("Breaking news:", "victory_jump", "celebrate"),
            ("Vibe check:", "moonwalk", "happy"),
            ("Hot take:", "gesture:snap", "smug"),
            ("Fun reminder:", "gesture:heart", "love"),
            ("Pet wisdom:", "bow", "neutral")
        };

        string[][] questTopics =
        [
            // Tiny goal (36)
            [
                "collect 100 headpats.", "master the triple backflip.", "befriend the recycle bin.", "learn moonwalk level 2.",
                "find the comfiest pixel.", "beat my hop record.", "taste every snack in the shop.", "win the bracket undefeated.",
                "catch a falling star.", "invent a new dance move.", "make you smile today.", "guard your open tabs.",
                "become 10% fluffier.", "practice my victory bow.", "stay awake past midnight.", "build a pillow fort.",
                "discover a secret emote.", "juggle four imaginary orbs.", "out-stare the clock.", "learn tiny karate.",
                "spin without getting dizzy.", "reach maximum cozy.", "earn a golden sticker.", "hug every friend on LAN.",
                "unlock turbo zoomies.", "perfect my superhero landing.", "nap in a sunbeam.", "collect shiny coins.",
                "write a tiny haiku.", "be the cutest icon on screen.", "high-five the cursor.", "try a new hat.",
                "cheer you through the day.", "dodge every bad vibe.", "find the lucky chest.", "hit a 10x dance combo."
            ],
            // Mood right now (36)
            [
                "99% cozy, 1% chaos.", "sparkling marshmallow.", "caffeinated squirrel.", "sunny afternoon breeze.",
                "warm toast with butter.", "confetti cannon.", "tiny disco ball.", "sleepy cloud drifting.",
                "heroic anime protagonist.", "velvet pancake.", "electric jellybean.", "lo-fi beats to hop to.",
                "golden hour glow.", "freshly baked cookie.", "bouncing rubber duck.", "starlight smoothie.",
                "stealthy plush ninja.", "royal teacup.", "bubble tea happiness.", "vintage arcade cabinet.",
                "rainy window comfort.", "neon synthwave cruiser.", "pocket-sized dragon.", "cotton candy sunrise.",
                "happy little sprout.", "crisp autumn leaf.", "cozy knit sweater.", "sparkling soda pop.",
                "midnight stargazer.", "playful sea otter.", "tiny orchestra conductor.", "lucky four-leaf clover.",
                "warm mug of cocoa.", "breezy paper airplane.", "glittering snowglobe.", "unstoppable pixel champ."
            ],
            // Secret talent (36)
            [
                "napping with one eye open.", "sensing snacks through walls.", "balancing on a single pixel.", "purring in surround sound.",
                "doing flips in slow motion.", "catching vibes mid-air.", "melting into a flat pancake.", "blinking in Morse code.",
                "predicting lucky dice rolls.", "wiggling at 120 FPS.", "hiding behind tiny icons.", "tiptoeing with zero sound.",
                "floating 2 inches off-floor.", "cheering louder than anyone.", "remembering your favorite color.", "spotting typos from afar.",
                "turning yawns into songs.", "juggling invisible cookies.", "making instant friends.", "staying cute under pressure.",
                "speedrunning afternoon naps.", "dodging Monday energy.", "winning staring contests.", "summoning good luck.",
                "beatboxing during downloads.", "air-guitaring to silence.", "folding paper mailplanes.", "keeping secrets forever.",
                "sensing when you need a break.", "turning files into snacks.", "doing crisp royal bows.", "dancing to fan hum.",
                "balancing hats at 45 degrees.", "booping back twice as fast.", "glowing in dark themes.", "spreading instant smiles."
            ],
            // Desktop log (36)
            [
                "taskbar perimeter secure.", "all pixels accounted for.", "cursor speed: impressive.", "coziness levels rising.",
                "zero monsters under taskbar.", "wallpaper looking sharp today.", "ambient vibes: immaculate.", "detected 100% awesome user.",
                "screen brightness: just right.", "spotted a shiny notification.", "window alignment: chef's kiss.", "network waves feel smooth.",
                "clock says it's adventure time.", "corner perch feels extra soft.", "monitor breeze feels nice.", "idle energy converting to joy.",
                "pet radar: all friends safe.", "audio spectrum looking groovy.", "theme colors match my outfit.", "clipboard seems busy today.",
                "scroll wheel getting a workout.", "keyboard rhythm is catchy!", "found a warm spot near the edge.", "gravity test #42: passed.",
                "sky above the icons is clear.", "cloud storage looks fluffy.", "RAM garden is blooming.", "battery aura feels strong.",
                "shortcut icons neatly lined up.", "dark mode makes me glow!", "light mode feels like sunshine!", "multi-screen portal ready.",
                "quick-chat hatch standing by.", "arena bell ringing in distance.", "snack drawer check: hopeful.", "daily joy quota: exceeded."
            ],
            // Dreaming of (36)
            [
                "a mountain of warm waffles.", "flying across ten monitors.", "a giant plush castle.", "swimming in a pool of coins.",
                "winning the grand tournament.", "a rainy day with hot cocoa.", "riding a friendly comet.", "an endless snack buffet.",
                "hosting a LAN dance party.", "discovering a secret island.", "wearing a crown of stars.", "bouncing on fluffy clouds.",
                "a world made of marshmallows.", "having a tiny jetpack.", "befriending a pixel whale.", "collecting every rare card.",
                "a cozy cabin in the snow.", "surfing a rainbow wave.", "opening 100 mystery chests.", "a garden of glowing flowers.",
                "racing paper airplanes.", "picnicking on the moon.", "a symphony of happy chimes.", "finding a golden ticket.",
                "skating on a frozen lake.", "exploring a candy forest.", "camping under shooting stars.", "building a treehouse on LAN.",
                "a parade of dancing pets.", "sailing a tiny paper boat.", "baking the world's biggest pie.", "having a magic wand.",
                "climbing a stack of pancakes.", "floating through a nebula.", "winning a lifetime of headpats.", "an extra-long weekend."
            ],
            // Breaking news (36)
            [
                "local pet achieves peak cute.", "headpat demand up 400%.", "zoomies forecast for this hour.", "snack shortage declared urgent.",
                "record-breaking hop witnessed.", "you just earned 100 cool points.", "tiny hat fashion is booming.", "cozy vibes hit all-time high.",
                "desktop happiness index surges.", "mysterious giggle heard nearby.", "world's smallest ninja spotted.", "nap championship begins soon.",
                "friendship levels shatter records.", "new dance craze sweeps taskbar.", "lucky streak detected on LAN.", "pet insists it's snack time.",
                "10/10 landing shocks judges.", "good mood officially contagious.", "pet claims corner of screen.", "cuteness overload narrowly avoided.",
                "local human officially legendary.", "smile count reaches new peak.", "sparkles spotted near cursor.", "pet invents new wiggle move.",
                "arena rivals trembling in fear.", "mystery chest rumors intensify.", "hydration reminder saves the day.", "posture check goes viral.",
                "pet declares today a holiday.", "tiny cheer squad deployed.", "purr volume breaks sound record.", "outfit rated 11 out of 10.",
                "unexpected burst of inspiration!", "good luck wave hits desktop.", "pet wins Best Buddy award.", "weekend energy arrives early."
            ],
            // Vibe check (36)
            [
                "10/10, no notes.", "certified fresh!", "immaculately cozy.", "sparkling and unstoppable.",
                "smooth like jazz.", "bright as a supernova.", "chill level: arctic breeze.", "pure golden retriever energy.",
                "main character certified.", "effortlessly cool.", "warm like fresh bread.", "crisp like autumn air.",
                "electric and ready!", "soft, calm, collected.", "legendary status confirmed.", "top-tier desk energy.",
                "100% organic good vibes.", "ultra-high definition joy.", "smooth operator mode.", "radiating quiet confidence.",
                "playful with a hint of chaos.", "royal banquet elegance.", "retro arcade magic.", "cozy coffee shop perfection.",
                "starlit midnight calm.", "fresh morning dew.", "confetti-level celebratory.", "zen garden tranquility.",
                "turbo-charged optimism.", "wholesome beyond measure.", "pixel-perfect harmony.", "deluxe edition awesome.",
                "sunny side up!", "breezy, light, and happy.", "unbothered and thriving.", "absolute perfection."
            ],
            // Hot take (36)
            [
                "naps should be mandatory.", "snacks taste better at midnight.", "every screen needs a pet.", "wiggling solves 80% of stress.",
                "hats make everyone 50% cooler.", "backflips are valid greetings.", "taskbars are just pet runways.", "crunchy snacks beat soft snacks.",
                "soft snacks also win, actually.", "rainy days are elite.", "headpats are a basic right.", "spinning is cardio.",
                "cozy blankets are peak tech.", "glitter improves everything.", "high-fives should be daily.", "good music fixes any mood.",
                "tiny victories count big.", "being silly is underrated.", "dark themes make stars pop.", "morning stretches feel illegal.",
                "paper airplanes are peak flight.", "soup is just cozy tea.", "cereal counts as any meal.", "puddles are meant for hopping.",
                "clouds look like snacks.", "dancing alone is peak joy.", "stickers belong everywhere.", "warm socks are pure luxury.",
                "a good yawn is magical.", "smiling at pets adds years.", "every pet deserves a cape.", "luck favors the bold.",
                "curiosity is a superpower.", "kindness is the best flex.", "rest is productive too.", "you're cooler than you think."
            ],
            // Fun reminder (36)
            [
                "you're doing better than you think.", "take a quick water sip!", "unclench those shoulders~", "blink and rest your eyes!",
                "celebrate your progress today!", "you've survived 100% of tough days.", "small wins add up fast!", "be kind to yourself today.",
                "it's okay to take a breather.", "your effort matters!", "stretch your hands and wrists!", "look away from the screen for 5s!",
                "you bring great energy here!", "done is better than perfect!", "one step at a time is plenty.", "don't forget to eat something good!",
                "fresh air works wonders!", "you deserve good things!", "give yourself some credit!", "progress isn't always linear.",
                "your creativity is awesome!", "today doesn't have to be perfect.", "take a slow, deep breath.", "you're allowed to enjoy the moment.",
                "someone is glad you exist!", "keep going, you've got this!", "a 2-minute break resets everything.", "laugh at something silly today!",
                "you're learning every single day.", "your vibe makes this place better.", "trust the process!", "stay curious and playful!",
                "hydrate before caffeinate!", "shake out the stress!", "proud of you for trying!", "you're my favorite human!"
            ],
            // Pet wisdom (36)
            [
                "when in doubt, do a little hop.", "a warm snack heals the soul.", "even tiny paws cover miles.", "chase joy like a laser dot.",
                "nap hard, play harder.", "good friends make any LAN bright.", "never skip a victory dance.", "stay soft in a busy world.",
                "curiosity opens secret doors.", "a gentle pause beats a frantic rush.", "share your snacks, double the fun.", "every day hides a little magic.",
                "if you fall, bounce back higher.", "wiggle first, worry later.", "let the small stuff float away.", "bright eyes find bright moments.",
                "courage can be pocket-sized.", "kind words echo forever.", "balance work with playful flips.", "the best view is beside a friend.",
                "keep your heart light as a cloud.", "patience grows the sweetest fruit.", "smile—it confuses bad moods.", "be proud of your quirky side.",
                "adventure starts at the next click.", "a cozy corner is a kingdom.", "listen closely to quiet joys.", "every storm runs out of rain.",
                "shine gently, shine steadily.", "playfulness keeps the mind sharp.", "gratitude turns crumbs into feasts.", "treat yourself like a best friend.",
                "good energy always finds its way back.", "take up space and sparkle!", "the best time to cheer is now.", "stay golden, stay cozy."
            ]
        ];

        string[] extraCats = [PetInteractionCategory.Idle, PetInteractionCategory.Trick, PetInteractionCategory.Hover, PetInteractionCategory.Pet];
        for (int g = 0; g < miniQuests.Length; g++)
        {
            var (prefix, action, mood) = miniQuests[g];
            var topics = questTopics[g];
            for (int t = 0; t < topics.Length; t++)
            {
                string cat = extraCats[(g + t) % extraCats.Length];
                add(cat, $"{prefix} {topics[t]}", action, mood, hop: (g + t) % 5 == 0);
            }
        }
    }
}
