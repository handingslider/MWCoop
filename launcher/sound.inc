// WAV mono PCM 16 bits en memoire, pour PlaySoundW.
static uint8_t *BeginMonoWav(std::vector<uint8_t> &w, uint32_t rate, uint32_t samples)
{
    uint32_t data = samples * 2;
    w.resize(44 + data);
    uint8_t *p = w.data();
    auto u32 = [&](int at, uint32_t v) { memcpy(p + at, &v, 4); };
    auto u16 = [&](int at, uint16_t v) { memcpy(p + at, &v, 2); };
    memcpy(p, "RIFF", 4); u32(4, 36 + data); memcpy(p + 8, "WAVEfmt ", 8); u32(16, 16); u16(20, 1); u16(22, 1);
    u32(24, rate); u32(28, rate * 2); u16(32, 2); u16(34, 16); memcpy(p + 36, "data", 4); u32(40, data);
    return p + 44;
}

// Menu principal de MSC : "buy" au clic (volume 0,4), "bolt_screw" au survol.
// Lecture seule depuis le jeu installe. Le tampon reste valide pendant la lecture asynchrone.
static std::vector<uint8_t> g_menuClick;
static void LoadMenuClick(const std::wstring &mscDir)
{
    if (mscDir.empty() || !g_menuClick.empty()) return;
    std::vector<uint8_t> bank;
    if (!ReadAll(mscDir + kGames[GAME_MSC].data + L"\\sharedassets1.resource", bank, 16 << 20)) return;

    // Les banques FSB5 peuvent changer de place. Identifier le PCM par son CRC pour
    // rester silencieux si le son ou le format change dans une autre version du jeu.
    const size_t samples = 8991, bytes = samples * 2;
    for (size_t pos = 0; pos + 60 <= bank.size(); ) {
        const uint8_t *p = bank.data() + pos;
        if (memcmp(p, "FSB5", 4)) return;
        auto u32 = [&](int at) { uint32_t v; memcpy(&v, p + at, 4); return v; };
        size_t header = size_t(60) + u32(12) + u32(16), data = u32(20);
        if (header + data > bank.size() - pos) return;
        if (u32(24) == 2 && data >= bytes && Crc32(p + header, bytes) == 0xb9afe979u) {
            uint8_t *out = BeginMonoWav(g_menuClick, 48000, samples);
            for (size_t i = 0; i < bytes; i += 2) {
                int16_t sample;
                memcpy(&sample, p + header + i, 2);
                sample = int16_t(sample * 0.4f);
                memcpy(out + i, &sample, 2);
            }
            return;
        }
        pos += header + data;
    }
}

static void MenuClick()
{
    if (g_menuClick.empty()) return;
    DWORD flags = SND_MEMORY | SND_ASYNC | SND_NODEFAULT;
    if (g_lobby != LB_NONE) flags |= SND_NOSTOP;   // ne pas couper les notifications du salon
    PlaySoundW((LPCWSTR)g_menuClick.data(), NULL, flags);
}
