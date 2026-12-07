using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Word Finder (75_WORDFINDER) rules, reimplemented independently from the
    // APK's serialized data (UIReview/apk-ui-analysis-20261130/75_WORDFINDER.md).
    // C# 5 only (also compiled by Windows PowerShell in the model test).
    //   [D] letters on a circle, the player swipes across them to spell a
    //       word; words sit in a crossword (across / down); found words fill
    //       their tiles; repeated words are flagged; shuffle re-orders the
    //       circle; hints place one letter on a tile; three level sets
    //       (easy / medium / hard); hint economy per tier: start 3 / 2 / 1,
    //       one extra hint every 4 levels, 3 / 2 / 0 letters placed at the
    //       start of every level.
    //   [I] the word list, the level order and sizes, the crossword layout
    //       algorithm, and that a word whose tiles are all revealed by hints
    //       counts as found. No original level data or text is used.
    [Serializable]
    public sealed class WordFinderRefSave
    {
        public int version;
        public int tier;
        public int level = 1;
        public int hints;
        public bool[] found;
        public bool[] revealed;
        public int[] wheel;
        public int hintState;
        public int wordsTotal;
    }

    public sealed class WordFinderRefWord
    {
        public string Text;
        public int X, Y;
        public bool Down;
        public int Cell(int k, int width) { return Down ? (Y + k) * width + X : Y * width + X + k; }
    }

    // Small deterministic generator (same sequence on every runtime).
    public sealed class WordFinderRefRng
    {
        private uint _state;
        public WordFinderRefRng(int seed) { _state = unchecked((uint)seed * 2654435761u + 12345u); if (_state == 0) _state = 1; }
        public uint State { get { return _state; } }
        public static WordFinderRefRng FromState(int state) { var r = new WordFinderRefRng(0); r._state = unchecked((uint)state); if (r._state == 0) r._state = 1; return r; }
        public int Next(int max)
        {
            _state ^= _state << 13; _state ^= _state >> 17; _state ^= _state << 5;
            return max <= 0 ? 0 : (int)(_state % (uint)max);
        }
    }

    public sealed class WordFinderRefLevel
    {
        public string Letters;                 // the base word (all circle letters)
        public readonly List<WordFinderRefWord> Words = new List<WordFinderRefWord>();
        public int Width, Height;
        public char[] Cells;                   // '\0' = no tile

        public int TileCount { get { int n = 0; foreach (char c in Cells) if (c != '\0') n++; return n; } }
        public int IndexOf(string word) { for (int i = 0; i < Words.Count; i++) if (Words[i].Text == word) return i; return -1; }
    }

    public sealed class WordFinderRefGame
    {
        public const int Tiers = 3, MinWord = 3, MaxGrid = 8;
        public static readonly string[] TierNames = { "EASY", "MEDIUM", "HARD" };
        public static readonly int[] StartHints = { 3, 2, 1 };            // [D] easy/medium/hardSettings.startNumHints
        public const int ExtraHintEvery = 4;                              // [D] extraHintEvery
        public static readonly int[] StartPlacedHints = { 3, 2, 0 };      // [D] numHintsToPlaceAtStartOfEachLevel
        private static readonly int[] MinWords = { 3, 4, 5 };             // [I]
        private static readonly int[] MaxWords = { 5, 6, 8 };             // [I]

        public const int Invalid = 0, NewWord = 1, Repeated = 2, TooShort = 3;

        private readonly WordFinderRefLevel _board;
        private readonly bool[] _found;
        private readonly bool[] _revealed;
        private int[] _wheel;
        private int _tier, _level, _hints, _wordsTotal;
        private WordFinderRefRng _rng;

        public int Tier { get { return _tier; } }
        public int Level { get { return _level; } }
        public int Hints { get { return _hints; } }
        public int WordsTotal { get { return _wordsTotal; } }
        public WordFinderRefLevel Board { get { return _board; } }
        public bool IsFound(int word) { return _found[word]; }
        public bool IsRevealed(int cell) { return _revealed[cell]; }
        public int[] Wheel { get { return (int[])_wheel.Clone(); } }
        public char WheelLetter(int slot) { return _board.Letters[_wheel[slot]]; }
        public int FoundCount { get { int n = 0; foreach (bool f in _found) if (f) n++; return n; } }
        public bool IsComplete { get { foreach (bool f in _found) if (!f) return false; return true; } }

        public static int ClampTier(int tier) { return Math.Max(0, Math.Min(Tiers - 1, tier)); }

        public WordFinderRefGame(int tier, int level, int hints)
        {
            _tier = ClampTier(tier); _level = Math.Max(1, level); _hints = Math.Max(0, hints);
            _board = BuildLevel(_tier, _level);
            _found = new bool[_board.Words.Count];
            _revealed = new bool[_board.Cells.Length];
            _rng = new WordFinderRefRng(_level * 7919 + _tier * 104729 + 17);
            _wheel = ScrambledWheel(_board.Letters.Length, _rng);
            // [D] free letters placed at the start of every level (not spent from the hint count).
            for (int i = 0; i < StartPlacedHints[_tier]; i++) { int cell; RevealOne(out cell); }
            CompleteRevealedWords();
        }

        private WordFinderRefGame(WordFinderRefLevel board) { _board = board; _found = new bool[board.Words.Count]; _revealed = new bool[board.Cells.Length]; }

        // ---- moves ----

        public string Spell(IList<int> slots)
        {
            var chars = new char[slots.Count];
            for (int i = 0; i < slots.Count; i++) chars[i] = WheelLetter(slots[i]);
            return new string(chars);
        }

        public int Submit(string word, out int index)
        {
            index = -1;
            if (word == null || word.Length < MinWord) return TooShort;
            index = _board.IndexOf(word.ToUpperInvariant());
            if (index < 0) return Invalid;
            if (_found[index]) return Repeated;
            _found[index] = true; _wordsTotal++;
            WordFinderRefWord w = _board.Words[index];
            for (int k = 0; k < w.Text.Length; k++) _revealed[w.Cell(k, _board.Width)] = true;
            return NewWord;
        }

        // Spends one hint: one letter of a word not yet found appears on its tile.
        public bool UseHint(out int cell, out List<int> completed)
        {
            completed = new List<int>(); cell = -1;
            if (_hints <= 0 || IsComplete) return false;
            if (!RevealOne(out cell)) return false;
            _hints--;
            completed = CompleteRevealedWords();
            return true;
        }

        private bool RevealOne(out int cell)
        {
            cell = -1;
            var open = new List<int>();
            for (int i = 0; i < _board.Words.Count; i++)
            {
                if (_found[i]) continue;
                var w = _board.Words[i];
                for (int k = 0; k < w.Text.Length; k++) { int c = w.Cell(k, _board.Width); if (!_revealed[c] && !open.Contains(c)) open.Add(c); }
            }
            if (open.Count == 0) return false;
            open.Sort();
            cell = open[_rng.Next(open.Count)];
            _revealed[cell] = true;
            return true;
        }

        // [I] A word whose tiles were all uncovered by hints counts as found.
        public List<int> CompleteRevealedWords()
        {
            var done = new List<int>();
            for (int i = 0; i < _board.Words.Count; i++)
            {
                if (_found[i]) continue;
                var w = _board.Words[i]; bool all = true;
                for (int k = 0; k < w.Text.Length && all; k++) all = _revealed[w.Cell(k, _board.Width)];
                if (all) { _found[i] = true; done.Add(i); }
            }
            return done;
        }

        public void Shuffle(Random random)
        {
            int n = _wheel.Length;
            var before = (int[])_wheel.Clone();
            for (int attempt = 0; attempt < 8; attempt++)
            {
                for (int i = n - 1; i > 0; i--) { int j = random.Next(i + 1); int t = _wheel[i]; _wheel[i] = _wheel[j]; _wheel[j] = t; }
                bool same = true; for (int i = 0; i < n && same; i++) same = _wheel[i] == before[i];
                if (!same) return;
            }
        }

        // Hints carried into the next level: one extra every ExtraHintEvery levels [D].
        public int HintsForNextLevel() { return _hints + (_level % ExtraHintEvery == 0 ? 1 : 0); }

        // Test helper: the next word still missing (or null).
        public string FirstMissingWord() { for (int i = 0; i < _found.Length; i++) if (!_found[i]) return _board.Words[i].Text; return null; }

        // Wheel slots that spell a word (each slot once), or null.
        public int[] SlotsFor(string word)
        {
            var used = new bool[_wheel.Length]; var slots = new int[word.Length];
            for (int k = 0; k < word.Length; k++)
            {
                int pick = -1;
                for (int s = 0; s < _wheel.Length && pick < 0; s++) if (!used[s] && WheelLetter(s) == word[k]) pick = s;
                if (pick < 0) return null;
                used[pick] = true; slots[k] = pick;
            }
            return slots;
        }

        private static int[] ScrambledWheel(int n, WordFinderRefRng rng)
        {
            var order = new int[n]; for (int i = 0; i < n; i++) order[i] = i;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                for (int i = n - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
                bool identity = true; for (int i = 0; i < n && identity; i++) identity = order[i] == i;
                if (!identity) break;
            }
            return order;
        }

        // ---- save ----

        public void WriteTo(WordFinderRefSave save)
        {
            save.version = 1; save.tier = _tier; save.level = _level; save.hints = _hints;
            save.found = (bool[])_found.Clone(); save.revealed = (bool[])_revealed.Clone(); save.wheel = (int[])_wheel.Clone();
            save.hintState = unchecked((int)_rng.State); save.wordsTotal = _wordsTotal;
        }

        public static WordFinderRefGame FromSave(WordFinderRefSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Unsupported Word Finder save.");
            if (save.tier < 0 || save.tier >= Tiers || save.level < 1 || save.level > 100000 || save.hints < 0 || save.hints > 999 || save.wordsTotal < 0) throw new ArgumentException("Invalid Word Finder progress.");
            var board = BuildLevel(save.tier, save.level);
            if (save.found == null || save.found.Length != board.Words.Count) throw new ArgumentException("Invalid found words.");
            if (save.revealed == null || save.revealed.Length != board.Cells.Length) throw new ArgumentException("Invalid revealed tiles.");
            if (save.wheel == null || save.wheel.Length != board.Letters.Length) throw new ArgumentException("Invalid letter circle.");
            var seen = new bool[save.wheel.Length];
            foreach (int v in save.wheel) { if (v < 0 || v >= seen.Length || seen[v]) throw new ArgumentException("Invalid letter circle."); seen[v] = true; }
            for (int c = 0; c < board.Cells.Length; c++) if (save.revealed[c] && board.Cells[c] == '\0') throw new ArgumentException("Revealed tile outside the grid.");
            var g = new WordFinderRefGame(board);
            g._tier = save.tier; g._level = save.level; g._hints = save.hints; g._wordsTotal = save.wordsTotal;
            Array.Copy(save.found, g._found, g._found.Length); Array.Copy(save.revealed, g._revealed, g._revealed.Length);
            for (int i = 0; i < g._found.Length; i++)
                if (g._found[i]) { var w = board.Words[i]; for (int k = 0; k < w.Text.Length; k++) if (!g._revealed[w.Cell(k, board.Width)]) throw new ArgumentException("Found word with hidden tiles."); }
            g._wheel = (int[])save.wheel.Clone();
            g._rng = WordFinderRefRng.FromState(save.hintState);
            return g;
        }

        // ---- levels ----

        // [I] Circle size grows with the level: easy 4 then 5 letters, medium 5
        // then 6, hard 6.
        public static int LettersFor(int tier, int level)
        {
            tier = ClampTier(tier);
            if (tier == 0) return level <= 20 ? 4 : 5;
            if (tier == 1) return level <= 30 ? 5 : 6;
            return 6;
        }

        private static readonly Dictionary<long, WordFinderRefLevel> _cache = new Dictionary<long, WordFinderRefLevel>();
        private static Dictionary<int, List<string>> _pools;
        private static string[] _dictionary;

        public static string[] Dictionary
        {
            get
            {
                if (_dictionary == null) _dictionary = WordList.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                return _dictionary;
            }
        }

        private static List<string> Pool(int tier, int letters)
        {
            if (_pools == null) _pools = new Dictionary<int, List<string>>();
            int key = tier * 16 + letters;
            List<string> pool;
            if (_pools.TryGetValue(key, out pool)) return pool;
            pool = new List<string>();
            foreach (string w in Dictionary)
            {
                if (w.Length != letters) continue;
                var seen = new HashSet<char>(); foreach (char c in w) seen.Add(c);
                if (seen.Count >= letters - 1) pool.Add(w);
            }
            var rng = new WordFinderRefRng(9001 + key * 31);
            for (int i = pool.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); string t = pool[i]; pool[i] = pool[j]; pool[j] = t; }
            _pools[key] = pool;
            return pool;
        }

        public static WordFinderRefLevel BuildLevel(int tier, int level)
        {
            tier = ClampTier(tier); level = Math.Max(1, level);
            long cacheKey = (long)tier * 1000000 + level;
            WordFinderRefLevel cached;
            lock (_cache) { if (_cache.TryGetValue(cacheKey, out cached)) return cached; }
            int letters = LettersFor(tier, level);
            var pool = Pool(tier, letters);
            // Levels after a size step restart from the beginning of the larger pool.
            int offset = level - 1;
            if (tier == 0 && level > 20) offset = level - 21;
            if (tier == 1 && level > 30) offset = level - 31;
            WordFinderRefLevel result = null;
            for (int k = 0; k < pool.Count && result == null; k++)
                result = TryBuild(pool[(offset * 7 + k) % pool.Count], MinWords[tier], MaxWords[tier]);
            if (result == null) throw new InvalidOperationException("No Word Finder level could be built.");
            lock (_cache) { if (!_cache.ContainsKey(cacheKey)) _cache[cacheKey] = result; }
            return result;
        }

        private static bool Fits(string word, int[] counts)
        {
            var left = (int[])counts.Clone();
            foreach (char c in word) { int i = c - 'A'; if (i < 0 || i >= 26 || --left[i] < 0) return false; }
            return true;
        }

        public static WordFinderRefLevel TryBuild(string baseWord, int minWords, int maxWords)
        {
            var counts = new int[26];
            foreach (char c in baseWord) counts[c - 'A']++;
            var words = new List<string>();
            foreach (string w in Dictionary)
                if (w != baseWord && w.Length >= MinWord && w.Length <= baseWord.Length && Fits(w, counts)) words.Add(w);
            words.Sort((a, b) => a.Length != b.Length ? b.Length - a.Length : string.CompareOrdinal(a, b));
            words.Insert(0, baseWord);
            if (words.Count > maxWords + 4) words.RemoveRange(maxWords + 4, words.Count - maxWords - 4);
            var layout = new WordFinderRefLayout();
            layout.Add(baseWord, 0, 0, false);
            for (int i = 1; i < words.Count && layout.Count < maxWords; i++) layout.TryPlace(words[i], MaxGrid);
            if (layout.Count < minWords) return null;
            return layout.ToLevel(baseWord);
        }

        // Independent word list (common English words, 3-7 letters).
        private const string WordList = ""
            + "ABLE ABOUT ABOVE ACE ACHE ACRE ACT ACTOR ACUTE ADD ADORE AFTER AGAIN AGE AGED AGENT AGO AGREE AHEAD AID AIDE "
            + "AIM AIMS AIR AIRS ALARM ALE ALERT ALIEN ALIKE ALIVE ALL ALONE ALONG ALSO ALTER AMBER AND ANGEL ANGER ANGLE "
            + "ANGRY ANIMAL ANT ANTLER ANY APE APES APPLE APRON APT ARC ARCH ARE AREA ARENA ARGUE ARISE ARM ARMOR ARMS ARMY "
            + "ART ASH ASIDE ASK ASSET ATE ATLAS AUNT AUTO AUTUMN AVID AWAY AWE AXE AXES BACK BAD BAG BAKE BAKER BALD BALL "
            + "BAN BAND BANE BANK BAR BARE BARK BARN BASE BASIC BASKET BAT BATH BAY BEACH BEAD BEAK BEAM BEAN BEAR BEARD "
            + "BEAST BEAT BED BEDS BEE BEER BEES BEG BEGIN BEING BELL BELOW BELT BENCH BEND BENT BERRY BEST BET BETS BIAS "
            + "BID BIG BIKE BILE BILL BIN BIND BIRD BIRTH BIT BITE BLACK BLADE BLAME BLAND BLANK BLAST BLEND BLESS BLIND "
            + "BLOCK BLOND BLOOD BLOOM BLUE BLUR BOAR BOARD BOAST BOAT BODY BOIL BOLD BOLT BOND BONE BONUS BOOK BOOM BOOST "
            + "BOOT BOOTH BORE BORN BOSS BOTH BOTTLE BOW BOWL BOX BOY BRAG BRAIN BRAN BRAND BRAT BRAVE BREAD BREAK BREW "
            + "BRICK BRIDE BRIEF BRIM BRING BROAD BROWN BRUSH BUD BUG BUILD BUILT BULB BUMP BUN BURN BURST BUS BUSH BUSY BUT "
            + "BUTTER BUTTON BUY CAB CABIN CABLE CACTUS CAFE CAGE CAKE CALF CALL CALM CAME CAMEL CAMERA CAMP CAN CANAL "
            + "CANDLE CANDY CANE CANOE CAP CAPE CAR CARD CARE CARGO CAROL CARROT CARRY CART CARVE CASE CASH CAST CASTLE CAT "
            + "CATCH CATER CATS CAUSE CAVE CEDAR CELL CENT CENTER CHAIN CHAIR CHALK CHARM CHART CHASE CHAT CHEAP CHECK CHEEK "
            + "CHEER CHEF CHESS CHEST CHIEF CHILD CHIME CHIN CHIP CHOP CHORD CIDER CITE CITY CIVIL CLAD CLAIM CLAM CLAN CLAP "
            + "CLAW CLAY CLEAN CLEAR CLERK CLIMB CLIP CLOAK CLOCK CLOSE CLOTH CLOUD CLOWN CLUB CLUE COACH COAL COAST COAT "
            + "COCOA CODE COIL COIN COLD COME CONE COOK COOKIE COOL COPE COPY CORAL CORD CORE CORN CORNER COST COSY COTTON "
            + "COULD COUNT COURT COVER COW CRAB CRANE CRASH CRATE CRAVE CREAM CREDIT CREST CREW CRIED CRIME CRISP CROP CROW "
            + "CROWN CRUST CRY CUB CUBE CUP CURE CURL CURVE CUT CUTE CYCLE DAD DAILY DAIRY DALE DAM DAME DAMP DANCE DARE "
            + "DARING DARK DART DASH DATA DATE DAWN DAY DAYS DEAD DEAF DEAL DEALT DEAN DEAR DEATH DEBT DECK DECOR DEED DEEP "
            + "DEER DELTA DEN DENSE DENT DEPOT DESERT DESK DEW DIAL DIARY DICE DID DIE DIED DIET DIG DIM DIN DINE DINER "
            + "DINNER DIP DIRE DIRECT DIRT DISC DISH DIVE DOCK DOCTOR DODGE DOES DOG DOME DONE DOOR DOSE DOT DOTE DOUBT "
            + "DOUGH DOVE DOWN DOZEN DRAFT DRAG DRAGON DRAIN DRAMA DRANK DRAW DREAM DRESS DREW DRIED DRIFT DRINK DRIP DRIVE "
            + "DRONE DROP DRUM DRY DUAL DUCK DUE DUG DUNE DUSK DUST DUTY DYE EACH EAGER EAGLE EAR EARLY EARN EARS EARTH EASE "
            + "EASEL EAST EASY EAT EATEN EATS EDGE EDIT EGG EGO ELBOW ELDER ELF ELM ELSE EMPTY END ENDS ENGINE ENJOY ENTER "
            + "ENTRY ENVY EPIC EQUAL ERA ERROR EVE EVEN EVENT EVER EVIL EXACT EXIT EXTRA EYE FABLE FACE FACT FADE FAIL FAINT "
            + "FAIR FAIRY FAITH FAKE FALL FALSE FAME FAMILY FAN FANCY FANS FAR FARE FARM FARMER FAST FAT FATE FATHER FEAR "
            + "FEAST FEAT FED FEE FEED FEEL FEET FELL FELT FENCE FERN FERRY FEVER FEW FIBER FIELD FIFTH FIG FIGHT FILE FILL "
            + "FILM FIN FINAL FIND FINE FIR FIRE FIRM FIRST FISH FIST FIT FIVE FIX FLAG FLAME FLASH FLAT FLAW FLED FLEET "
            + "FLESH FLEW FLIP FLOAT FLOCK FLOOD FLOOR FLOUR FLOW FLOWER FLUID FLUTE FLY FOAM FOCUS FOE FOG FOLD FOLK FOND "
            + "FONT FOOD FOOL FOOT FOR FORCE FORD FORE FOREST FORGE FORK FORM FORT FORTH FOUL FOUND FOUR FOX FRAME FREE "
            + "FRESH FRIEND FROG FROM FRONT FROST FRUIT FRY FUDGE FUEL FULL FUN FUND FUR FUSE FUTURE GAIN GALE GAME GAP GAPS "
            + "GARAGE GARDEN GAS GATE GAVE GEAR GEM GEMS GET GIANT GIFT GINGER GIRL GIVE GIVEN GLAD GLASS GLOBE GLOVE GLOW "
            + "GLUE GOAL GOAT GOLD GOLF GONE GOOD GOT GOWN GRAB GRACE GRADE GRAIN GRAM GRAND GRANT GRAPE GRAPH GRASS GRAVE "
            + "GRAY GREAT GREED GREEN GREET GREW GRID GRIEF GRILL GRIM GRIN GRIP GROAN GROUP GROVE GROW GUARD GUESS GUEST "
            + "GUIDE GUITAR GULF GUM GUN GUST GUT GUY HABIT HAD HAIL HAIR HALF HALL HALT HAM HAMMER HAND HANG HAPPY HARE "
            + "HARM HARP HARSH HAS HASTE HAT HATCH HATE HAUL HAVE HAWK HAY HAZE HEAD HEAL HEAP HEAR HEARD HEART HEAT HEAVY "
            + "HEDGE HEEL HELD HELLO HELM HELMET HELP HEN HER HERB HERD HERE HERO HID HIDE HIGH HIKE HILL HIM HINGE HINT HIP "
            + "HIRE HIS HIT HOBBY HOG HOLD HOLE HOLY HOME HONEY HOOD HOOK HOP HOPE HORN HORSE HOSE HOST HOT HOTEL HOUR HOUSE "
            + "HOW HUB HUE HUG HUGE HUM HUMAN HUMOR HUNT HUNTER HURT HUT ICE ICY IDEA IDEAL IDLE ILL IMAGE INCH INK INN "
            + "INNER INPUT INSECT IRON IRONY ISLAND ISLE ISSUE ITEM ITS IVORY IVY JACKET JADE JAIL JAM JAR JAW JELLY JEST "
            + "JET JEWEL JOB JOG JOIN JOINT JOKE JOY JUDGE JUG JUICE JUMP JUNGLE JUST KEEN KEEP KEG KEPT KETTLE KEY KICK KID "
            + "KIN KIND KING KISS KIT KITE KITTEN KNEE KNEW KNIFE KNIT KNOCK KNOT KNOW LAB LABEL LACE LACK LAD LADDER LADY "
            + "LAID LAKE LAMB LAME LAMP LAND LANE LAP LARGE LASER LAST LATE LATER LAUGH LAW LAY LAYER LEAD LEAF LEAN LEAP "
            + "LEARN LEAST LEAVE LED LEFT LEG LEMON LEND LENS LESS LET LETTER LEVEL LICK LID LIE LIES LIFE LIFT LIGHT LIKE "
            + "LILY LIMB LIME LIMIT LINE LINEN LINK LION LIP LIST LISTEN LIT LIVE LIVER LIZARD LOAD LOAF LOAN LOCAL LOCK "
            + "LODGE LOFT LOG LOGIC LONE LONG LOOK LOOP LOOSE LORD LOSE LOSS LOST LOT LOUD LOVE LOVER LOW LOWER LOYAL LUCK "
            + "LUCKY LUMP LUNAR LUNCH LUNG LURE LUTE MAD MADE MAGIC MAGNET MAID MAIL MAIN MAJOR MAKE MAKER MALE MALL MAN "
            + "MANE MANY MAP MAPLE MARBLE MARCH MARE MARK MARKET MASK MAST MASTER MAT MATCH MATE MAY MAYOR MAZE MEADOW MEAL "
            + "MEAN MEAT MEDAL MEDIA MEET MELON MELT MEMO MEN MEND MENU MERCY MERE MERIT MESH MESS MET METAL METER MICE "
            + "MIGHT MILD MILE MILK MILL MIND MINE MINOR MINT MINUTE MIRROR MISS MIST MIX MOAT MOB MODE MODEL MOLE MOM MONEY "
            + "MONK MONKEY MONTH MOOD MOON MOP MORAL MORE MOSS MOST MOTH MOTHER MOTOR MOUNT MOUSE MOUTH MOVE MOVIE MUCH MUD "
            + "MUG MULE MUSE MUSIC MUST MUTE NAIL NAME NAP NAPKIN NAVY NEAR NEAT NECK NEED NEEDLE NERVE NEST NET NETS NEVER "
            + "NEW NEWS NEXT NICE NICER NIGHT NINE NOBLE NOD NODE NODS NOISE NONE NOON NOR NORM NORTH NOSE NOT NOTE NOUN "
            + "NOVEL NOW NURSE NUT NUTS OAK OAR OAT OATH OBEY OCEAN ODD ODDS ODOR OFF OFFER OFTEN OIL OILS OLD OLIVE OMEN "
            + "ONCE ONE ONES ONION ONLY ONTO OPEN OPERA ORAL ORANGE ORB ORBIT ORDER ORE ORGAN OTHER OTTER OUGHT OUNCE OUR "
            + "OUT OUTER OVEN OVER OWE OWED OWL OWLS OWN OWNER OWNS PACE PACK PAD PAGE PAID PAIL PAIN PAINT PAIR PAL PALACE "
            + "PALE PALM PAN PANE PANEL PAPER PAR PARADE PARK PARROT PART PARTY PASS PAST PASTA PASTE PAT PATCH PATH PAUSE "
            + "PAW PAY PEA PEACE PEACH PEAK PEAR PEARL PEAS PEDAL PEEL PEER PEN PENCIL PENNY PENS PEPPER PERCH PEST PET "
            + "PETAL PETS PHONE PHOTO PIANO PICK PIE PIECE PIER PIERCE PIG PILE PILOT PIN PINCH PINE PINK PINT PIPE PIRATE "
            + "PIT PITCH PIZZA PLACE PLAIN PLAN PLANE PLANET PLANT PLATE PLAY PLAZA PLEA PLOT PLUG PLUM POCKET POD POEM POET "
            + "POINT POLAR POLE POLL POND PONY POOL POOR POP PORCH PORE PORK PORT POSE POST POT POUCH POUND POUR POWER PRAY "
            + "PRESS PREY PRICE PRIDE PRIEST PRIME PRINT PRIZE PRO PROOF PROP PROUD PRUNE PUB PULL PULSE PUMP PUN PUNCH PUP "
            + "PUPIL PUPPY PURE PURSE PUSH PUT PUZZLE QUEEN QUEST QUICK QUIET QUILT QUITE QUOTE RABBIT RACE RACK RADAR RADIO "
            + "RAFT RAG RAGE RAID RAIL RAIN RAISE RAISIN RAKE RALLY RAM RAMP RAN RANCH RANG RANGE RANK RAP RAPID RARE RAT "
            + "RATE RATED RATIO RATS RAVEN RAW RAY REACH REACT READ READY REAL REALM REAM REAP REAR REBEL RECENT RECIPE RED "
            + "REED REEF REIN RELAY RELY RENT RENTAL REPLY REST RESTED RIB RIBBON RICE RICH RID RIDE RIDER RIDGE RIFE RIFLE "
            + "RIFT RIGHT RIM RING RINK RINSE RIOT RIP RIPE RISE RISEN RISK RITE RIVER ROAD ROAM ROAR ROAST ROB ROBE ROBIN "
            + "ROBOT ROCK ROCKET ROCKY ROD RODE ROLE ROLL ROOF ROOM ROOT ROPE ROSE ROSY ROT ROUGH ROUND ROUTE ROW ROYAL RUB "
            + "RUDE RUG RUIN RULE RUM RUMOR RUN RURAL RUSH RUST RYE SACK SAD SADDLE SAFE SAG SAGE SAID SAIL SAILOR SAKE "
            + "SALAD SALE SALMON SALON SALT SAME SAND SANE SANG SANK SAP SAT SAUCE SAVE SAW SAY SCALE SCAN SCAR SCARE SCARF "
            + "SCENE SCENT SCORE SCOUT SCRAP SCREW SEA SEAL SEAM SEASON SEAT SECRET SEE SEED SEEK SEEM SEEN SELF SELL SEND "
            + "SENSE SENT SERVE SET SETS SEVEN SEW SHADE SHADOW SHAKE SHAPE SHARE SHARK SHARP SHED SHEEP SHEET SHELF SHELL "
            + "SHIFT SHINE SHIP SHIRT SHOCK SHOE SHOP SHORE SHORT SHOT SHOUT SHOW SHUT SHY SICK SIDE SIFT SIGH SIGN SILENT "
            + "SILK SILVER SIN SING SINGER SINK SIP SIRE SIREN SISTER SIT SITE SIX SIZE SKATE SKI SKILL SKIN SKIP SKIRT SKY "
            + "SLAB SLAM SLAP SLATE SLED SLEEP SLICE SLID SLIDE SLIM SLIP SLOPE SLOT SLOW SLY SMART SMEAR SMELL SMILE SMOKE "
            + "SNACK SNAIL SNAKE SNAP SNOW SOAK SOAP SOAR SOB SOCK SODA SOFA SOFT SOIL SOLAR SOLD SOLE SOLID SOLVE SOME SON "
            + "SONG SOON SORE SORT SOUL SOUND SOUP SOUR SOUTH SOY SPA SPACE SPAN SPAR SPARE SPARK SPEAK SPEAR SPEED SPELL "
            + "SPEND SPICE SPIDER SPIKE SPIN SPINE SPIT SPITE SPOON SPORT SPOT SPRAY SPRING SPRITE SPY SQUAD STACK STAFF "
            + "STAGE STAIN STAIR STAKE STALE STAMP STAND STAR STARE START STATE STAY STEAK STEAM STEEL STEEP STEM STEP STERN "
            + "STEW STICK STILL STING STIR STOCK STOLEN STONE STOOL STOP STORE STORM STORY STOVE STRAW STREAM STREET STRIDE "
            + "STRING STRIP STRIPE STUCK STUDY STYLE SUB SUCH SUGAR SUIT SUITE SUM SUMMER SUN SUNG SUNK SUNNY SUNSET SUPER "
            + "SURE SWAMP SWAN SWAP SWEAR SWEAT SWEEP SWEET SWIFT SWIM SWING SWORD TAB TABLE TABLET TAG TAIL TAILOR TAKE "
            + "TAKEN TALE TALES TALK TALL TAME TAN TANK TAP TAPE TAPS TAR TASK TASTE TEA TEACH TEAL TEAM TEAMS TEAPOT TEAR "
            + "TEARS TEAS TEE TEEN TEETH TELL TEN TEND TENDER TENNIS TENOR TENS TENT TERM TERN TEST TEXT THAN THANK THAT "
            + "THEM THEME THEN THERE THEY THICK THIN THING THINK THIRD THIS THORN THOSE THREAD THREE THRONE THROW THUMB "
            + "TICKET TIDE TIDY TIE TIED TIES TIGER TIGHT TILE TILL TIMBER TIME TIMER TIN TINDER TINS TINT TINY TIP TIPS "
            + "TIRE TIRED TITLE TOAD TOAST TOE TOES TOKEN TOLD TOLL TOMATO TON TONE TONS TOO TOOK TOOL TOOTH TOP TOPIC TOPS "
            + "TORCH TORE TORN TOTAL TOUCH TOUGH TOUR TOURS TOW TOWER TOWN TOXIC TOY TOYS TRACE TRACK TRADE TRAIL TRAIN "
            + "TRAIT TRAM TRAP TRAY TREAD TREAT TREE TREND TRENDS TRIAL TRIBE TRICK TRIED TRIM TRIO TRIP TROOP TRUCK TRUE "
            + "TRULY TRUNK TRUST TRUTH TRY TUB TUBE TUG TULIP TUNA TUNE TUNNEL TURN TURTLE TUTOR TWICE TWIN TWIST TWO TYPE "
            + "ULTRA UNCLE UNDER UNIT UNITE UNREST UNTIL UPON UPPER UPSET URBAN URGE USAGE USE USED USER USUAL VAIN VALID "
            + "VALUE VALVE VAN VAPOR VASE VAST VAT VAULT VEIL VEIN VELVET VENT VERB VERSE VERY VEST VET VETS VIA VIDEO VIEW "
            + "VIGOR VINE VIOLA VIOLIN VISA VISIT VITAL VIVID VOCAL VOICE VOID VOTE VOW WADE WAG WAGE WAGON WAIST WAIT WAKE "
            + "WALK WALL WALLET WALNUT WAND WANT WAR WARD WARM WARN WART WARY WAS WASH WASTE WATCH WATER WAVE WAVY WAX WAY "
            + "WAYS WEAK WEAR WEARY WEAVE WEB WED WEDGE WEED WEEK WELL WENT WERE WEST WET WHAT WHEAT WHEEL WHEN WHERE WHICH "
            + "WHILE WHIP WHO WHOLE WHY WIDE WIDEN WIDTH WIFE WIG WILD WILL WILT WIN WIND WINDOW WINE WING WINK WINTER WIPE "
            + "WIRE WISE WISH WIT WITCH WITH WIZARD WOE WOK WOKE WOLF WOMAN WOMEN WON WOOD WOOL WORD WORE WORK WORLD WORM "
            + "WORN WORRY WORTH WOUND WOVE WOW WRAP WRIST WRITE WRONG YACHT YAK YAM YARD YARN YEAR YELL YELLOW YES YET YIELD "
            + "YOGA YOU YOUNG YOUR YOUTH ZAP ZEBRA ZERO ZIP ZONE ZOO "
            ;
    }

    // Greedy crossword placement: every new word crosses at least one placed
    // word, never touches another word side by side, and keeps the grid
    // within MaxGrid x MaxGrid. Ties prefer more crossings, then the smaller
    // and squarer grid.
    internal sealed class WordFinderRefLayout
    {
        private readonly Dictionary<long, char> _grid = new Dictionary<long, char>();
        private readonly Dictionary<long, int> _dirs = new Dictionary<long, int>();   // bit 1 across, bit 2 down
        private readonly List<WordFinderRefWord> _words = new List<WordFinderRefWord>();
        public int Count { get { return _words.Count; } }

        private static long Key(int x, int y) { return (long)(x + 1000) * 1048576L + (y + 1000); }
        private static int KeyX(long k) { return (int)(k >> 20) - 1000; }
        private static int KeyY(long k) { return (int)(k & 0xFFFFF) - 1000; }

        public void Add(string word, int x, int y, bool down)
        {
            for (int k = 0; k < word.Length; k++)
            {
                long c = down ? Key(x, y + k) : Key(x + k, y);
                _grid[c] = word[k];
                int d; _dirs.TryGetValue(c, out d); _dirs[c] = d | (down ? 2 : 1);
            }
            _words.Add(new WordFinderRefWord { Text = word, X = x, Y = y, Down = down });
        }

        private void Bounds(out int minX, out int minY, out int maxX, out int maxY)
        {
            minX = minY = int.MaxValue; maxX = maxY = int.MinValue;
            foreach (long k in _grid.Keys)
            {
                int x = KeyX(k), y = KeyY(k);
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
            }
        }

        private bool Has(int x, int y) { return _grid.ContainsKey(Key(x, y)); }

        // Returns a score (crossings first, then smaller / squarer grid) or -1.
        private int Score(string word, int sx, int sy, bool down, int maxGrid)
        {
            int dx = down ? 0 : 1, dy = down ? 1 : 0, cross = 0;
            if (Has(sx - dx, sy - dy) || Has(sx + dx * word.Length, sy + dy * word.Length)) return -1;
            int minX, minY, maxX, maxY; Bounds(out minX, out minY, out maxX, out maxY);
            for (int k = 0; k < word.Length; k++)
            {
                int x = sx + dx * k, y = sy + dy * k;
                char c;
                if (_grid.TryGetValue(Key(x, y), out c))
                {
                    if (c != word[k] || (_dirs[Key(x, y)] & (down ? 2 : 1)) != 0) return -1;
                    cross++;
                }
                else if (Has(x + dy, y + dx) || Has(x - dy, y - dx)) return -1;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
            }
            if (cross == 0 || cross == word.Length) return -1;
            int w = maxX - minX + 1, h = maxY - minY + 1;
            if (w > maxGrid || h > maxGrid) return -1;
            return cross * 10000 - w * h * 10 - Math.Abs(w - h);
        }

        public bool TryPlace(string word, int maxGrid)
        {
            foreach (var placed in _words) if (placed.Text == word) return false;
            var cells = new List<long>(_grid.Keys);
            cells.Sort((a, b) => KeyY(a) != KeyY(b) ? KeyY(a) - KeyY(b) : KeyX(a) - KeyX(b));
            int best = -1, bx = 0, by = 0; bool bd = false;
            foreach (long key in cells)
            {
                int x = KeyX(key), y = KeyY(key);
                char c = _grid[key];
                for (int i = 0; i < word.Length; i++)
                {
                    if (word[i] != c) continue;
                    for (int d = 0; d < 2; d++)
                    {
                        bool down = d == 1;
                        int sx = down ? x : x - i, sy = down ? y - i : y;
                        int s = Score(word, sx, sy, down, maxGrid);
                        if (s > best) { best = s; bx = sx; by = sy; bd = down; }
                    }
                }
            }
            if (best < 0) return false;
            Add(word, bx, by, bd);
            return true;
        }

        public WordFinderRefLevel ToLevel(string letters)
        {
            int minX, minY, maxX, maxY; Bounds(out minX, out minY, out maxX, out maxY);
            var level = new WordFinderRefLevel();
            level.Letters = letters; level.Width = maxX - minX + 1; level.Height = maxY - minY + 1;
            level.Cells = new char[level.Width * level.Height];
            foreach (var w in _words)
            {
                var moved = new WordFinderRefWord { Text = w.Text, X = w.X - minX, Y = w.Y - minY, Down = w.Down };
                level.Words.Add(moved);
                for (int k = 0; k < w.Text.Length; k++) level.Cells[moved.Cell(k, level.Width)] = w.Text[k];
            }
            return level;
        }
    }
}
