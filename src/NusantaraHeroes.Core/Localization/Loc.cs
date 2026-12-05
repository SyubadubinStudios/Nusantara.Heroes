namespace NusantaraHeroes.Core.Localization;

public enum GameLanguage : byte
{
    Indonesian = 0,
    English = 1
}

public readonly record struct LocalizedText(string Id, string En)
{
    public string Get(GameLanguage lang) => lang == GameLanguage.English ? En : Id;
    public override string ToString() => Id;
}

public static class UiText
{
    private static readonly Dictionary<string, LocalizedText> Entries = new(StringComparer.Ordinal)
    {
        ["app.title"] = new("Nusantara Heroes: Rise of the Archipelago", "Nusantara Heroes: Rise of the Archipelago"),
        ["app.subtitle"] = new("Penerus Spiritual Heroes of Might & Magic III dengan Jiwa Nusantara", "A Spiritual Successor to Heroes of Might & Magic III with Indonesian Soul"),
        ["app.tagline"] = new(
            "Ketika kerajaan jatuh, pusaka-pusaka kuno memanggil para pahlawan Nusantara. Satukan kepulauan, bangkitkan legenda, dan taklukkan kegelapan yang telah menunggu sejak awal zaman.",
            "When kingdoms fall, ancient heirlooms summon the heroes of Nusantara. Unite the archipelago, awaken legends, and conquer the darkness waiting since the dawn of time."),
        ["app.credit_short"] = new("Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios", "Created by Ariana Mischa Fadhila of Syubadubin Studios"),

        ["menu.new_campaign"] = new("Mulai Ekspedisi Baru", "New Expedition"),
        ["menu.quick_skirmish"] = new("Pertempuran Cepat (Demo Taktis)", "Quick Tactical Skirmish"),
        ["menu.colossal_boss"] = new("Tantang Batara Kala (Boss Kolosal)", "Challenge Batara Kala (Colossal Boss)"),
        ["menu.continue"] = new("Lanjutkan Permainan", "Continue Saved Game"),
        ["menu.encyclopedia"] = new("Lontar Nusantara (Faksi & Pusaka)", "Nusantara Codex (Factions & Relics)"),
        ["menu.credits"] = new("Kredit Wayang", "Scrolling Credits"),
        ["menu.exit"] = new("Keluar", "Exit"),
        ["menu.back"] = new("Kembali", "Back"),
        ["menu.start_game"] = new("Berangkat ke Kepulauan", "Launch Expedition"),

        ["setup.choose_expansion"] = new("Pilih Babak Ekspansi", "Select Expansion Chapter"),
        ["setup.choose_faction"] = new("Pilih Kerajaan / Faksi", "Select Kingdom / Faction"),
        ["setup.choose_hero"] = new("Pilih Pahlawan Utama", "Select Starting Hero"),

        ["res.gold"] = new("Keping Mas", "Gold"),
        ["res.wood"] = new("Kayu Jati", "Timber"),
        ["res.stone"] = new("Batu Candi", "Stone"),
        ["res.spice"] = new("Rempah", "Spice"),
        ["res.sulfur"] = new("Belerang", "Sulfur"),
        ["res.crystal"] = new("Kristal Pusaka", "Crystal"),

        ["hud.day"] = new("Hari", "Day"),
        ["hud.week"] = new("Pekan", "Week"),
        ["hud.month"] = new("Bulan", "Month"),
        ["hud.end_turn"] = new("Akhiri Giliran", "End Turn"),
        ["hud.town"] = new("Keraton", "Town"),
        ["hud.hero"] = new("Pahlawan", "Hero"),
        ["hud.spells"] = new("Kitab Ilmu", "Spellbook"),
        ["hud.dynasty"] = new("Dinasti", "Dynasty"),
        ["hud.relations"] = new("Relasi", "Bonds"),
        ["hud.decree"] = new("Titah Raja", "Decree"),
        ["hud.pusaka"] = new("Pusaka Langit", "Sky Relics"),
        ["hud.save"] = new("Simpan", "Save"),
        ["hud.menu"] = new("Menu", "Menu"),
        ["hud.movement"] = new("Gerak", "Move"),
        ["hud.mana"] = new("Sakti", "Mana"),
        ["hud.level"] = new("Tingkat", "Lvl"),
        ["hud.pusaka_progress"] = new("Tujuh Pusaka Langit", "Seven Sky Relics"),

        ["battle.title"] = new("Medan Perang Nusantara", "Nusantara Tactical Battlefield"),
        ["battle.round"] = new("Ronde", "Round"),
        ["battle.wait"] = new("Tunggu", "Wait"),
        ["battle.defend"] = new("Bertahan", "Defend"),
        ["battle.cast"] = new("Rapal Ilmu", "Cast Spell"),
        ["battle.auto"] = new("Otomatis", "Auto-Battle"),
        ["battle.retreat"] = new("Mundur", "Retreat"),
        ["battle.victory"] = new("KEMENANGAN GEMILANG!", "GLORIOUS VICTORY!"),
        ["battle.defeat"] = new("PASUKAN GUGUR", "ARMY DEFEATED"),
        ["battle.continue"] = new("Kembali ke Peta Kepulauan", "Return to Archipelago"),
        ["battle.boss_phase"] = new("Fase Boss Kolosal", "Colossal Boss Phase"),

        ["town.build"] = new("Bangun", "Construct"),
        ["town.built"] = new("Terbangun", "Built"),
        ["town.recruit"] = new("Rekrut", "Recruit"),
        ["town.close"] = new("Keluar Keraton", "Leave Town"),
        ["town.buildings"] = new("Bangunan Keraton", "Keraton Structures"),
        ["town.creatures"] = new("Rekrutmen Pasukan", "Creature Recruitment"),
        ["town.garrison"] = new("Pasukan Pahlawan", "Hero Army"),
        ["town.daily_income"] = new("Pendapatan Harian", "Daily Income"),

        ["season.kemarau"] = new("Musim Kemarau (+Gerak & Emas)", "Dry Season (+Move & Gold)"),
        ["season.hujan"] = new("Musim Hujan (+Pertumbuhan & Sakti)", "Monsoon (+Growth & Mana)"),
        ["season.purnama"] = new("Purnama Suci (+Moral & Ilmu)", "Sacred Full Moon (+Morale & Magic)"),
        ["season.gerhana"] = new("Gerhana Batara Kala (+XP & Ancaman)", "Batara Kala Eclipse (+XP & Threat)"),

        ["credits.title"] = new("Kredit & Penghormatan", "Credits & Tribute"),
        ["credits.replay"] = new("Putar Ulang", "Replay"),
        ["credits.back"] = new("Kembali ke Layar Utama", "Back to Title")
    };

    public static string Get(string key, GameLanguage lang) =>
        Entries.TryGetValue(key, out var text) ? text.Get(lang) : key;
}
