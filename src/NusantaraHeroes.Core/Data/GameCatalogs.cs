using NusantaraHeroes.Core.Localization;
using NusantaraHeroes.Core.Model;

namespace NusantaraHeroes.Core.Data;

public sealed record HeroTemplate(
    string Id,
    string Name,
    LocalizedText Title,
    HeroClass HeroClass,
    FactionId DefaultFaction,
    int BaseAttack,
    int BaseDefense,
    int BaseSpellPower,
    int BaseKnowledge,
    string PortraitKey,
    string StartingSpellId,
    LocalizedText Specialty,
    LocalizedText Bio);

public enum SpellTargetKind : byte
{
    EnemyStack = 0,
    EnemyAll = 1,
    FriendlyStack = 2,
    FriendlyAll = 3,
    Summon = 4
}

public sealed record SpellDefinition(
    string Id,
    LocalizedText Name,
    MagicSchool School,
    int Tier,
    int ManaCost,
    SpellTargetKind TargetKind,
    int BasePower,
    int PowerPerSpellPower,
    string EffectTag,
    LocalizedText Description);

public sealed record ArtifactDefinition(
    string Id,
    LocalizedText Name,
    bool IsSkyRelic,
    int AttackBonus,
    int DefenseBonus,
    int SpellPowerBonus,
    int KnowledgeBonus,
    int MoraleBonus,
    int LuckBonus,
    int MovementBonus,
    string IconKey,
    LocalizedText Lore);

public sealed record ExpansionDefinition(
    ExpansionId Id,
    LocalizedText Name,
    LocalizedText Subtitle,
    LocalizedText Objective,
    LocalizedText StoryIntro,
    FactionId RecommendedFaction,
    string RecommendedHeroId,
    int MapSeed,
    int MapWidth,
    int MapHeight,
    string ColossalBossId);

public sealed record BuildingDefinition(
    TownBuildingId Id,
    LocalizedText Name,
    LocalizedText EffectSummary,
    ResourceBundle Cost,
    int DwellingTier = 0);

public sealed record MythologicalEventChoice(
    string Id,
    LocalizedText Label,
    LocalizedText OutcomeText,
    ResourceBundle ResourceDelta,
    int EclipseThreatDelta,
    int ProsperityDelta,
    int DynastyLegacyDelta,
    int HeroManaDelta = 0,
    int HeroXpDelta = 0,
    string? BonusCreatureId = null,
    int BonusCreatureCount = 0);

public sealed record MythologicalEventDefinition(
    string Id,
    LocalizedText Title,
    LocalizedText Narrative,
    IReadOnlyList<MythologicalEventChoice> Choices);

public sealed record CouncilDecreeDefinition(
    CouncilDecreeId Id,
    LocalizedText Name,
    LocalizedText Description,
    ResourceBundle ActivationCost);

public static class GameCatalogs
{
    public static readonly IReadOnlyList<HeroTemplate> Heroes =
    [
        // KESATRIA
        new("gajah_mada", "Gajah Mada", new("Mahapatih Majapahit", "Grand Vizier of Majapahit"),
            HeroClass.Kesatria, FactionId.Majapahit, 4, 3, 1, 2, "gajah_mada", "sumpah_palapa",
            new("+2 Serangan untuk Bhayangkara & Prajurit Tombak", "+2 Attack for Bhayangkara & Spearmen"),
            new("Pengucap Sumpah Palapa yang bertekad mempersatukan seluruh kepulauan Dwipantara.", "Oath-bearer of Sumpah Palapa sworn to unite the entire Dwipantara archipelago.")),
        new("sultan_hasanuddin", "Sultan Hasanuddin", new("Ayam Jantan dari Timur", "Rooster of the East"),
            HeroClass.Kesatria, FactionId.BoneSulawesi, 4, 2, 2, 2, "gajah_mada", "berkah_keris",
            new("+20% Kekuatan Pasukan Laut & Phinisi", "+20% Naval & Phinisi Army Strength"),
            new("Panglima gagah berani dari Makassar yang menggetarkan armada penjajah.", "Fearless commander of Makassar whose fleets dominate the eastern seas.")),
        new("prabu_siliwangi", "Prabu Siliwangi", new("Raja Agung Pajajaran", "Sovereign of Pajajaran"),
            HeroClass.Kesatria, FactionId.Pajajaran, 3, 4, 2, 2, "gajah_mada", "akar_rimba",
            new("Harimau Putih mendapat +2 Kecepatan & +1 Moral", "White Tigers gain +2 Speed & +1 Morale"),
            new("Raja bijaksana Pakuan yang ditemani kawanan Maung Bodas penjaga rimba.", "Wise king of Pakuan accompanied by spectral White Tigers.")),
        new("laksamana_malahayati", "Laksamana Malahayati", new("Laksamana Samudra", "Grand Sea Admiral"),
            HeroClass.Kesatria, FactionId.Sriwijaya, 3, 3, 2, 3, "si_pitung", "badai_muson",
            new("+300 Langkah Pelayaran & +1 Keberuntungan", "+300 Sea Movement & +1 Luck"),
            new("Komandan armada laut perempuan pertama yang menguasai jalur rempah Nusantara.", "Legendary naval admiral mastering every strait of the archipelago.")),

        // PENDEKAR
        new("si_pitung", "Si Pitung", new("Pendekar Betawi", "Champion of Betawi"),
            HeroClass.Pendekar, FactionId.Majapahit, 4, 2, 1, 2, "si_pitung", "berkah_keris",
            new("+2 Keberuntungan & serangan pertama +20% damage", "+2 Luck & +20% opening strike damage"),
            new("Jawara silat pembela rakyat kecil dengan golok perak dan ketangkasan tak tertandingi.", "People's silat champion famed for dazzling speed and silver golok mastery.")),
        new("jaka_tingkir", "Jaka Tingkir", new("Pendekar Pajang", "Warrior of Pajang"),
            HeroClass.Pendekar, FactionId.Pajajaran, 3, 3, 2, 2, "si_pitung", "ajian_rawa_rontek",
            new("+15% HP seluruh pasukan jarak dekat", "+15% HP for all melee stacks"),
            new("Pendekar sakti penakluk buaya sungai yang mewarisi kesaktian Pajang.", "Famed river-taming warrior blessed with resilient martial vigor.")),
        new("panji_asmarabangun", "Panji Asmarabangun", new("Ksatria Pengembara", "Wandering Prince"),
            HeroClass.Pendekar, FactionId.BaliRaya, 3, 2, 2, 3, "si_pitung", "cahaya_surya",
            new("+25% kecepatan menjalin Relasi Pahlawan", "+25% faster Hero Relationship affinity"),
            new("Pangeran pengelana penguasa seni keris, gamelan, dan diplomasi kerajaan.", "Wandering prince mastering keris combat, gamelan, and royal diplomacy.")),

        // RESI
        new("mpu_tantular", "Mpu Tantular", new("Resi Bhinneka Tunggal Ika", "Sage of Unity"),
            HeroClass.Resi, FactionId.BaliRaya, 1, 2, 4, 4, "mpu_tantular", "halilintar_indra",
            new("Mantra Ilmu Langit & Pusaka +25% daya sakti", "Ilmu Langit & Pusaka spells gain +25% potency"),
            new("Pujangga suci penulis Kakawin Sutasoma yang meredakan konflik antarkerajaan.", "Revered poet-sage whose sacred verses unite rival kingdoms.")),
        new("dang_hyang_nirartha", "Dang Hyang Nirartha", new("Pendeta Suci Bali", "High Priest of Bali"),
            HeroClass.Resi, FactionId.BaliRaya, 1, 3, 3, 4, "mpu_tantular", "embun_penyembuh",
            new("Memulihkan +10 Sakti setiap pagi di wilayah suci", "Regenerates +10 Mana every dawn"),
            new("Resi agung pendiri pura-pura tebing Bali Raya yang membimbing Barong Agung.", "Great sage founder of Bali's cliffside temples guiding Barong Agung.")),
        new("panglima_burung", "Panglima Burung", new("Wali Rimba Borneo", "Guardian of Borneo"),
            HeroClass.Resi, FactionId.DayakBorneo, 2, 2, 4, 3, "mpu_tantular", "akar_rimba",
            new("Enggang Sakti & Naga Sungai mendapat +3 Serangan", "Sacred Hornbills & River Nagas gain +3 Attack"),
            new("Pelindung mistis suku Dayak yang muncul saat rimba Kalimantan terancam.", "Mystical Dayak guardian appearing whenever Borneo's sacred forests face peril.")),

        // DUKUN SAKTI
        new("calon_arang", "Calon Arang", new("Ratu Ilmu Roh", "Queen of Spirit Lore"),
            HeroClass.DukunSakti, FactionId.AlamGaib, 1, 1, 5, 4, "calon_arang", "sumpah_leak",
            new("Mantra Ilmu Roh -2 biaya Sakti & +20% damage", "Ilmu Roh spells cost -2 Mana & deal +20% damage"),
            new("Penguasa lontar kuno yang memerintah pasukan roh dan api gaib Banaspati.", "Master of forbidden lontar scrolls commanding spirits and Banaspati flame.")),
        new("ki_ageng_selo", "Ki Ageng Selo", new("Penangkap Petir", "Lightning Catcher"),
            HeroClass.DukunSakti, FactionId.Majapahit, 2, 2, 4, 3, "calon_arang", "halilintar_indra",
            new("Halilintar Indra memicu efek lumpuh singkat", "Indra's Thunderbolt deals bonus shock damage"),
            new("Tokoh sakti legendaris dari Tanah Jawa yang terkenal mampu menangkap petir dengan tangan kosong.", "Legendary Javanese mystic famed for catching lightning bare-handed."))
    ];

    public static readonly IReadOnlyList<SpellDefinition> Spells =
    [
        // ILMU LANGIT
        new("halilintar_indra", new("Halilintar Indra", "Indra's Thunderbolt"), MagicSchool.IlmuLangit, 1, 6,
            SpellTargetKind.EnemyStack, 35, 18, "Damage",
            new("Menyambar satu barisan musuh dengan petir langit dari kahyangan.", "Strikes a single enemy stack with celestial lightning.")),
        new("cahaya_surya", new("Cahaya Surya Majapahit", "Majapahit Sunburst"), MagicSchool.IlmuLangit, 2, 10,
            SpellTargetKind.EnemyAll, 24, 11, "DamageAll",
            new("Memancarkan sinar matahari suci ke seluruh musuh di medan perang.", "Sears every hostile stack on the battlefield with golden sunlight.")),
        new("perisai_dewata", new("Perisai Dewata", "Aegis of the Gods"), MagicSchool.IlmuLangit, 1, 5,
            SpellTargetKind.FriendlyStack, 30, 5, "Shield",
            new("Mengurangi kerusakan yang diterima satu pasukan sekutu sebesar 30% selama 3 ronde.", "Reduces incoming damage on an allied stack by 30% for 3 rounds.")),
        new("hujan_meteor_pusaka", new("Hujan Bintang Dwipantara", "Archipelago Starfall"), MagicSchool.IlmuLangit, 3, 16,
            SpellTargetKind.EnemyAll, 45, 18, "DamageAll",
            new("Memanggil hujan meteor emas raksasa yang membakar seluruh barisan lawan.", "Calls down blazing golden meteors across all enemy forces.")),

        // ILMU ALAM
        new("akar_rimba", new("Akar Rimba Purba", "Primal Jungle Roots"), MagicSchool.IlmuAlam, 1, 5,
            SpellTargetKind.EnemyStack, 20, 8, "Slow",
            new("Melilit kaki musuh dengan akar beringin: damage ringan dan -3 Kecepatan.", "Entangles an enemy stack in banyan roots: damage and -3 Speed.")),
        new("badai_muson", new("Badai Muson Nusantara", "Monsoon Tempest"), MagicSchool.IlmuAlam, 2, 11,
            SpellTargetKind.EnemyAll, 26, 12, "DamageSlowAll",
            new("Hujan badai kepulauan menerjang semua musuh sekaligus memperlambat gerak mereka.", "Monsoon gales batter and slow every enemy stack.")),
        new("semburan_merapi", new("Semburan Merapi", "Merapi Pyroclasm"), MagicSchool.IlmuAlam, 3, 14,
            SpellTargetKind.EnemyStack, 70, 28, "Damage",
            new("Letusan lahar gunung berapi menghancurkan satu target dengan daya ledak tinggi.", "Volcanic magma blast dealing massive single-target devastation.")),
        new("embun_penyembuh", new("Embun Suci Tirta", "Sacred Tirta Dew"), MagicSchool.IlmuAlam, 1, 6,
            SpellTargetKind.FriendlyStack, 45, 22, "Heal",
            new("Menyembuhkan luka pasukan sekutu dan membangkitkan prajurit yang baru gugur.", "Heals and revives fallen warriors in a friendly stack.")),

        // ILMU ROH
        new("sumpah_leak", new("Sumpah Api Leak", "Leak Flame Curse"), MagicSchool.IlmuRoh, 1, 6,
            SpellTargetKind.EnemyStack, 28, 15, "DamageCurse",
            new("Api gaib membakar target dan mengutuknya agar selalu menghasilkan damage minimum.", "Spectral flames burn and curse the target to deal minimum damage.")),
        new("panggilan_arwah", new("Panggilan Roh Leluhur", "Summon Ancestral Spirits"), MagicSchool.IlmuRoh, 2, 12,
            SpellTargetKind.Summon, 8, 3, "SummonSpirit",
            new("Memanggil barisan Roh Hutan untuk bertempur di sisi pahlawan.", "Summons a stack of Forest Spirits to fight at your side.")),
        new("kabut_gaib", new("Kabut Alam Gaib", "Shroud of Alam Gaib"), MagicSchool.IlmuRoh, 2, 9,
            SpellTargetKind.EnemyStack, 0, 1, "Blind",
            new("Menyelimuti musuh dengan kabut mistis sehingga kehilangan 1 giliran penuh.", "Blinds an enemy stack in eerie mist, skipping its next turn.")),
        new("belenggu_kala", new("Belenggu Waktu Kala", "Shackles of Time"), MagicSchool.IlmuRoh, 3, 15,
            SpellTargetKind.EnemyAll, 30, 14, "CurseAll",
            new("Melemahkan seluruh musuh dan menguras semangat tempur mereka.", "Curses and damages every enemy stack on the field.")),

        // ILMU PUSAKA
        new("berkah_keris", new("Berkah Pamor Keris", "Keris Blessing"), MagicSchool.IlmuPusaka, 1, 5,
            SpellTargetKind.FriendlyStack, 25, 5, "Bless",
            new("Membuat pasukan sekutu selalu menghasilkan damage maksimum +25% selama 3 ronde.", "Allied stack deals maximum damage +25% for 3 rounds.")),
        new("sumpah_palapa", new("Semangat Sumpah Palapa", "Oath of Palapa"), MagicSchool.IlmuPusaka, 2, 10,
            SpellTargetKind.FriendlyAll, 2, 1, "HasteAll",
            new("Seluruh pasukan sekutu mendapat +3 Kecepatan dan +20% Serangan selama 3 ronde!", "All friendly stacks gain +3 Speed and +20% Attack for 3 rounds!")),
        new("ajian_rawa_rontek", new("Ajian Rawa Rontek", "Rawa Rontek Resilience"), MagicSchool.IlmuPusaka, 2, 9,
            SpellTargetKind.FriendlyStack, 65, 28, "HealShield",
            new("Ilmu kebal kuno: menyembuhkan besar sekaligus memberi perisai pertahanan.", "Ancient invulnerability rite: major healing plus protective ward.")),
        new("bangkitkan_leluhur", new("Kebangkitan Dwipantara", "Awakening of Dwipantara"), MagicSchool.IlmuPusaka, 3, 16,
            SpellTargetKind.FriendlyAll, 55, 20, "HealAll",
            new("Cahaya Tujuh Pusaka memulihkan seluruh pasukan dan memicu aura Moral Agung.", "Radiance of the Seven Relics heals all allies and surges Morale.")),
    ];

    public static readonly IReadOnlyList<ArtifactDefinition> Artifacts =
    [
        // THE SEVEN SKY RELICS (TUJUH PUSAKA LANGIT)
        new("keris_mpu_gandring", new("Keris Mpu Gandring", "Keris of Mpu Gandring"), true,
            AttackBonus: 4, DefenseBonus: 1, SpellPowerBonus: 1, KnowledgeBonus: 0, MoraleBonus: 1, LuckBonus: 1, MovementBonus: 0,
            "keris_mpu_gandring",
            new("Pusaka Langit I — Keris legendaris berenergi membara yang meningkatkan ketajaman seluruh serangan pasukan.", "Sky Relic I — Legendary blazing Javanese keris amplifying army offense.")),
        new("kujang_siliwangi", new("Kujang Prabu Siliwangi", "Kujang of Prabu Siliwangi"), true,
            AttackBonus: 2, DefenseBonus: 3, SpellPowerBonus: 2, KnowledgeBonus: 1, MoraleBonus: 1, LuckBonus: 0, MovementBonus: 200,
            "kujang_siliwangi",
            new("Pusaka Langit II — Bilah sakral Pajajaran yang memberi kelincahan rimba dan daya sihir alam.", "Sky Relic II — Sacred Sundanese blade granting swiftness and nature magic.")),
        new("tombak_kiai_plered", new("Tombak Kiai Plered", "Spear Kiai Plered"), true,
            AttackBonus: 3, DefenseBonus: 3, SpellPowerBonus: 0, KnowledgeBonus: 0, MoraleBonus: 2, LuckBonus: 0, MovementBonus: 100,
            "tombak_kiai_plered",
            new("Pusaka Langit III — Tombak pusaka penembus zirah yang mengobarkan semangat tempur.", "Sky Relic III — Armor-piercing heirloom spear elevating battle morale.")),
        new("badik_raja_bone", new("Badik Raja Bone", "Badik of the King of Bone"), true,
            AttackBonus: 3, DefenseBonus: 1, SpellPowerBonus: 1, KnowledgeBonus: 1, MoraleBonus: 1, LuckBonus: 2, MovementBonus: 250,
            "badik_raja_bone",
            new("Pusaka Langit IV — Pusaka kehormatan Bugis pemberi keberuntungan tinggi dan kelincahan pelayaran.", "Sky Relic IV — Bugis heirloom of honor granting supreme Luck and navigation speed.")),
        new("mahkota_sriwijaya", new("Mahkota Sriwijaya", "Crown of Sriwijaya"), true,
            AttackBonus: 2, DefenseBonus: 2, SpellPowerBonus: 3, KnowledgeBonus: 4, MoraleBonus: 2, LuckBonus: 1, MovementBonus: 150,
            "mahkota_sriwijaya",
            new("Pusaka Langit V — Mahkota zamrud kemaharajaan maritim yang memperbesar cadangan Sakti.", "Sky Relic V — Emerald maritime crown multiplying magical knowledge and charisma.")),
        new("cakra_sudarsana", new("Cakra Sudarsana Majapahit", "Majapahit Celestial Chakra"), true,
            AttackBonus: 3, DefenseBonus: 2, SpellPowerBonus: 4, KnowledgeBonus: 2, MoraleBonus: 0, LuckBonus: 2, MovementBonus: 0,
            "cakra_sudarsana",
            new("Pusaka Langit VI — Cakra emas berkilau pemecah kutukan Alam Gaib.", "Sky Relic VI — Radiant golden disc shattering Alam Gaib curses.")),
        new("genta_suci_bali", new("Genta Suci Bali", "Sacred Temple Bell of Bali"), true,
            AttackBonus: 1, DefenseBonus: 3, SpellPowerBonus: 3, KnowledgeBonus: 3, MoraleBonus: 2, LuckBonus: 2, MovementBonus: 100,
            "genta_suci_bali",
            new("Pusaka Langit VII — Genta perunggu kuno yang menyegel kembali gerbang Batara Kala.", "Sky Relic VII — Ancient bronze bell resonating to reseal Batara Kala's gate."))
    ];

    public static readonly IReadOnlyList<ExpansionDefinition> Expansions =
    [
        new(ExpansionId.RiseOfMajapahit,
            new("Rise of Majapahit", "Rise of Majapahit"),
            new("Babak I — Sumpah Penyatuan Dwipantara", "Chapter I — Oath of the Archipelago"),
            new("Kumpulkan minimal 3 Pusaka Langit atau taklukkan Avatar Batara Kala di Kaldera Merapi.", "Collect at least 3 Sky Relics or defeat the Avatar of Batara Kala at Merapi Caldera."),
            new("Setelah segel kuno retak, Kerajaan Majapahit mengangkat panji Surya Wilwatikta untuk menyatukan kepulauan dan mengamankan Tujuh Pusaka Langit.",
                "As the ancient seal fractures, Majapahit raises the Surya Wilwatikta banner to unite the islands and reclaim the Seven Sky Relics."),
            FactionId.Majapahit, "gajah_mada", 202601, 28, 22, "boss_batara_kala"),

        new(ExpansionId.SecretsOfNusantara,
            new("Secrets of Nusantara", "Secrets of Nusantara"),
            new("Babak II — Rahasia Rimba Borneo & Pura Suci", "Chapter II — Mysteries of Borneo & Bali"),
            new("Temukan 3 Pusaka Langit yang tersembunyi di Candi kuno dan taklukkan Antaboga Purba.", "Uncover 3 hidden Sky Relics in ancient Candis and best Primordial Antaboga."),
            new("Kabut tebal menyelimuti pedalaman Kalimantan dan gunung suci Bali. Para Resi dan pendekar Dayak bersatu membuka rahasia leluhur.",
                "Ancient mists cloak Borneo's deep rivers and Bali's sacred peaks. Sages and Mandau warriors unite to awaken ancestral lore."),
            FactionId.BaliRaya, "mpu_tantular", 202602, 28, 22, "boss_antaboga_purba"),

        new(ExpansionId.TheSouthernQueen,
            new("The Southern Queen", "The Southern Queen"),
            new("Babak III — Gelombang Laut Kidul", "Chapter III — Tides of the Southern Sea"),
            new("Kuasai pelabuhan Phinisi, kumpulkan 3 Pusaka Langit, dan hadapi Penjaga Samudra Selatan.", "Command Phinisi harbors, gather 3 Sky Relics, and confront the Southern Ocean Leviathan."),
            new("Ombak zamrud di selatan bergolak hebat. Armada Sriwijaya dan pelaut Bugis Bone berlayar menuju pusaran mistis Laut Kidul.",
                "Emerald swells surge across the southern sea. Sriwijaya fleets and Bugis Phinisi mariners sail into a mythic maelstrom."),
            FactionId.Sriwijaya, "laksamana_malahayati", 202603, 28, 22, "boss_leviathan_selatan"),

        new(ExpansionId.WrathOfBataraKala,
            new("Wrath of Batara Kala", "Wrath of Batara Kala"),
            new("Babak IV — Gerhana Terakhir Nusantara", "Chapter IV — The Final Eclipse"),
            new("Bertahan melawan kebangkitan Alam Gaib dan kalahkan Avatar Batara Kala!", "Withstand the surge of Alam Gaib and vanquish the Avatar of Batara Kala!"),
            new("Matahari berubah merah darah. Legiun Alam Gaib menyerbu pulau-pulau Nusantara—hanya pahlawan sejati yang mampu menyegel kembali Sang Dewa Waktu.",
                "The sun bleeds crimson. Legions of Alam Gaib spill across the archipelago—only true heroes can reseal the Devourer of Time."),
            FactionId.Pajajaran, "prabu_siliwangi", 202604, 28, 22, "boss_batara_kala")
    ];

    public static readonly IReadOnlyList<BuildingDefinition> Buildings =
    [
        new(TownBuildingId.PendopoAgung, new("Pendopo Agung", "Grand Royal Pendopo"),
            new("+1.500 Keping Mas setiap hari", "+1,500 Gold per day"), new(Gold: 2000, Wood: 5, Stone: 5)),
        new(TownBuildingId.BentengKeraton, new("Benteng Keraton", "Keraton Stone Citadel"),
            new("+50% Pertumbuhan pasukan mingguan", "+50% Weekly creature growth"), new(Gold: 2500, Wood: 6, Stone: 8)),
        new(TownBuildingId.CandiIlmu, new("Candi Ilmu (Menara Sihir)", "Candi of Lore (Mage Guild)"),
            new("Membuka mantra tingkat lanjut untuk pahlawan yang berkunjung", "Unlocks higher-tier spells for visiting heroes"), new(Gold: 1800, Wood: 4, Stone: 4, Crystal: 2)),
        new(TownBuildingId.PasarRempah, new("Pasar Rempah Nusantara", "Archipelago Spice Bazaar"),
            new("+500 Mas & +2 Rempah tiap hari", "+500 Gold & +2 Spice daily"), new(Gold: 1200, Wood: 5, Stone: 2)),
        new(TownBuildingId.PelabuhanPhinisi, new("Pelabuhan Kapal Phinisi", "Phinisi Shipyard"),
            new("+250 langkah gerak untuk seluruh pahlawan", "+250 movement for all heroes"), new(Gold: 1600, Wood: 8, Stone: 2)),
        new(TownBuildingId.BalaiDinasti, new("Balai Trahing Dinasti", "Hall of the Dynasty"),
            new("+25 Poin Dinasti per pekan & +1 Moral pasukan", "+25 Dynasty Legacy/week & +1 Morale"), new(Gold: 2200, Stone: 5, Spice: 3, Crystal: 1)),
        new(TownBuildingId.DwellingTier1, new("Barak Tingkat 1", "Tier 1 Barracks"), new("Membuka rekrutmen Tier 1", "Unlocks Tier 1 recruitment"), new(Gold: 600, Wood: 2), 1),
        new(TownBuildingId.DwellingTier2, new("Padepokan Tingkat 2", "Tier 2 Pavilion"), new("Membuka rekrutmen Tier 2", "Unlocks Tier 2 recruitment"), new(Gold: 1000, Wood: 3, Stone: 2), 2),
        new(TownBuildingId.DwellingTier3, new("Gelanggang Tingkat 3", "Tier 3 Arena"), new("Membuka rekrutmen Tier 3", "Unlocks Tier 3 recruitment"), new(Gold: 1500, Wood: 4, Stone: 3), 3),
        new(TownBuildingId.DwellingTier4, new("Ksatrian Tingkat 4", "Tier 4 Sanctum"), new("Membuka rekrutmen Tier 4", "Unlocks Tier 4 recruitment"), new(Gold: 2200, Wood: 4, Stone: 4, Spice: 1), 4),
        new(TownBuildingId.DwellingTier5, new("Mandala Tingkat 5", "Tier 5 Mandala"), new("Membuka rekrutmen Tier 5", "Unlocks Tier 5 recruitment"), new(Gold: 3000, Wood: 5, Stone: 5, Sulfur: 2), 5),
        new(TownBuildingId.DwellingTier6, new("Kandang Agung Tingkat 6", "Tier 6 Grand Bastion"), new("Membuka rekrutmen Tier 6", "Unlocks Tier 6 recruitment"), new(Gold: 4500, Wood: 6, Stone: 6, Crystal: 2), 6),
        new(TownBuildingId.DwellingTier7, new("Puncak Pusaka Tingkat 7", "Tier 7 Apex Spire"), new("Membuka rekrutmen makhluk legendaris Tier 7!", "Unlocks legendary Tier 7 creature recruitment!"), new(Gold: 7500, Wood: 8, Stone: 8, Sulfur: 3, Crystal: 4), 7),
    ];

    public static readonly IReadOnlyList<MythologicalEventDefinition> MythologicalEvents =
    [
        new("evt_purnama_merah",
            new("Purnama Merah di Atas Candi", "Crimson Full Moon Above the Candi"),
            new("Langit kepulauan memerah saat segel Batara Kala bergetar. Para Resi mengusulkan upacara ruwatan agung, sementara panglima perang ingin memanfaatkan energi gerhana untuk merekrut pasukan.",
                "The archipelago sky turns crimson as Batara Kala's seal shudders. Sages advise a grand purification ritual, while warlords wish to rally volunteers."),
            [
                new("ruwatan", new("Laksanakan Ruwatan Agung (-800 Mas, -15 Ancaman Kala, +40 Dinasti)", "Perform Grand Ruwatan (-800 Gold, -15 Eclipse Threat, +40 Legacy)"),
                    new("Gamelan suci bergema menenangkan bumi; retakan segel Batara Kala menyusut!", "Sacred gamelan calms the land; Batara Kala's seal stabilizes!"),
                    new(Gold: -800), -15, +10, +40, HeroManaDelta: 25),
                new("wajib_bela", new("Kobarkan Semangat Perang (+8 Prajurit Tier 1, +250 XP)", "Sound the War Drums (+8 Tier 1 Warriors, +250 XP)"),
                    new("Rakyat Nusantara berbondong mengangkat senjata bergabung dengan barisan pahlawan!", "Archipelago volunteers march eagerly beneath your royal banner!"),
                    ResourceBundle.Zero, +5, +5, +20, HeroXpDelta: 250, BonusCreatureId: "TIER1", BonusCreatureCount: 8)
            ]),
        new("evt_kapal_rempah",
            new("Armada Rempah dari Maluku", "Spice Fleet from Maluku"),
            new("Konvoi kapal Phinisi bermuatan cengkeh, pala, dan kristal vulkanik merapat di pelabuhan kerajaanmu mencari perlindungan dari bajak laut gaib.",
                "A convoy of Phinisi ships laden with cloves, nutmeg, and volcanic crystal seeks royal escort from spectral raiders."),
            [
                new("kawal", new("Kawal Armada (+1.800 Mas, +4 Rempah, +2 Kristal)", "Escort the Fleet (+1,800 Gold, +4 Spice, +2 Crystal)"),
                    new("Para saudagar membalas perlindunganmu dengan peti emas dan rempah berharga!", "Grateful merchants reward your banner with gold chests and rare spices!"),
                    new(Gold: 1800, Spice: 4, Crystal: 2), 0, +12, +30),
                new("bagikan", new("Bagikan ke Rakyat (+20 Kemakmuran, +50 Poin Dinasti)", "Share with the People (+20 Prosperity, +50 Dynasty Legacy)"),
                    new("Nama dinastimu harum di seluruh pulau; kesetiaan rakyat memuncak!", "Your dynasty's generosity echoes across every island!"),
                    new(Gold: 600, Spice: 2), -5, +20, +50)
            ]),
        new("evt_nyi_roro_kidul",
            new("Bisikan Nyi Roro Kidul", "Whisper of the Southern Queen"),
            new("Kabut zamrud naik dari pantai selatan. Utusan Ratu Pantai Selatan menawarkan berkah samudra bagi pemimpin yang menghormati keseimbangan laut.",
                "Emerald mist rises from the southern cliffs. An envoy of the Queen of the Southern Sea offers oceanic blessings to a respectful ruler."),
            [
                new("sesaji", new("Persembahkan Sesaji Laut (-500 Mas, +3 Kristal, +30 Sakti, +350 XP)", "Offer Sea Tribute (-500 Gold, +3 Crystal, +30 Mana, +350 XP)"),
                    new("Ombak selatan bersinar zamrud — para pahlawanmu menerima kearifan samudra!", "Southern waves shimmer emerald — your heroes gain ancient oceanic wisdom!"),
                    new(Gold: -500, Crystal: 3), -8, +8, +35, HeroManaDelta: 30, HeroXpDelta: 350),
                new("tantang", new("Tegaskan Kedaulatan Keraton (+1.200 Mas, +3 Belerang)", "Assert Keraton Sovereignty (+1,200 Gold, +3 Sulfur)"),
                    new("Pantai bergemuruh namun harta karam dari dasar laut terdampar di dermaga!", "The tide thunders, casting sunken imperial treasures onto your shores!"),
                    new(Gold: 1200, Sulfur: 3), +6, 0, +25)
            ]),
        new("evt_gunung_merapi",
            new("Getaran Gunung Merapi", "Tremors of Mount Merapi"),
            new("Abu vulkanik menghujani ladang, menyingkap urat belerang dan batu candi purba namun menaikkan geliat makhluk Alam Gaib.",
                "Volcanic ash dusts the terraces, uncovering veins of sulfur and basalt while stirring Alam Gaib creatures."),
            [
                new("tambang", new("Kerahkan Penambang (+6 Batu, +5 Belerang, +800 Mas)", "Dispatch Miners (+6 Stone, +5 Sulfur, +800 Gold)"),
                    new("Batu candi dan belerang murni memenuhi gudang keraton!", "Pure volcanic sulfur and candi stone fill the royal storehouses!"),
                    new(Gold: 800, Stone: 6, Sulfur: 5), +8, -4, +15),
                new("doa_resi", new("Pimpin Doa Para Resi (-12 Ancaman Kala, +2 Pendekar Tier 4)", "Lead Resi Meditation (-12 Eclipse Threat, +2 Tier 4 Elites)"),
                    new("Lahar mereda dan para pendekar pertapa turun gunung memperkuat pasukanmu!", "The caldera calms and mountain elites descend to join your cause!"),
                    ResourceBundle.Zero, -12, +10, +35, BonusCreatureId: "TIER4", BonusCreatureCount: 2)
            ])
    ];

    public static readonly IReadOnlyList<CouncilDecreeDefinition> Decrees =
    [
        new(CouncilDecreeId.SumpahPalapa,
            new("Titah Sumpah Palapa", "Sumpah Palapa Decree"),
            new("Seluruh pahlawan mendapat +250 Gerak/hari dan +2 Serangan/Pertahanan selama 1 pekan.", "All heroes gain +250 Move/day and +2 Attack/Defense for 1 week."),
            new(Gold: 500)),
        new(CouncilDecreeId.ArmadaRempah,
            new("Titah Armada Rempah", "Spice Fleet Decree"),
            new("Kerajaan memperoleh +700 Keping Mas & +2 Rempah tambahan setiap hari selama 1 pekan.", "Kingdom earns +700 Gold & +2 Spice bonus every day for 1 week."),
            new(Gold: 400)),
        new(CouncilDecreeId.SemadiResi,
            new("Titah Semadi Resi", "Resi Meditation Decree"),
            new("Seluruh pahlawan mendapat +3 Daya Sihir & pemulihan penuh Sakti tiap pagi.", "All heroes gain +3 Spell Power & full Mana restoration each dawn."),
            new(Gold: 450, Crystal: 1)),
        new(CouncilDecreeId.WajibMiliter,
            new("Titah Bhayangkara Nusantara", "Bhayangkara Levy Decree"),
            new("+40% pertumbuhan pasukan di seluruh Keraton pada pergantian pekan.", "+40% creature growth across all towns on the next weekly cycle."),
            new(Gold: 600, Wood: 2))
    ];

    private static readonly Dictionary<string, HeroTemplate> HeroesById = Heroes.ToDictionary(h => h.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, SpellDefinition> SpellsById = Spells.ToDictionary(s => s.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, ArtifactDefinition> ArtifactsById = Artifacts.ToDictionary(a => a.Id, StringComparer.Ordinal);
    private static readonly Dictionary<ExpansionId, ExpansionDefinition> ExpansionsById = Expansions.ToDictionary(e => e.Id);
    private static readonly Dictionary<TownBuildingId, BuildingDefinition> BuildingsById = Buildings.ToDictionary(b => b.Id);

    public static HeroTemplate GetHero(string id) => HeroesById[id];
    public static SpellDefinition GetSpell(string id) => SpellsById[id];
    public static ArtifactDefinition GetArtifact(string id) => ArtifactsById[id];
    public static ExpansionDefinition GetExpansion(ExpansionId id) => ExpansionsById[id];
    public static BuildingDefinition GetBuilding(TownBuildingId id) => BuildingsById[id];
}
