// Textos das nossas janelas. A ordem dos idiomas é a de GameOptions.Language.
static class Texts
{
    public static int Language { get; set; } // 0 = inglês, o padrão

    static T Pick<T>(T english, T spanish, T russian, T indonesian, T thai, T portuguese) => Language switch
    {
        1 => spanish, 2 => russian, 3 => indonesian, 4 => thai, 5 => portuguese, _ => english
    };

    // Cada idioma aparece com o próprio nome.
    public static readonly string[] Languages = ["English", "Español", "Русский", "Bahasa Indonesia", "ไทย", "Português"];

    public static string Graphics => Pick("GRAPHICS", "GRÁFICOS", "ГРАФИКА", "GRAFIS", "กราฟิก", "GRÁFICOS");
    public static string Game => Pick("GAME", "JUEGO", "ИГРА", "PERMAINAN", "เกม", "JOGO");
    public static string General => Pick("GENERAL", "GENERAL", "ОБЩИЕ", "UMUM", "ทั่วไป", "GERAL");

    public static string Gpu => Pick("GRAPHICS CARD", "TARJETA GRÁFICA", "ВИДЕОКАРТА", "KARTU GRAFIS", "การ์ดจอ", "PLACA DE VÍDEO");
    public static string WindowsDefault => Pick("Windows default", "Predeterminada de Windows", "По умолчанию Windows", "Bawaan Windows", "ค่าเริ่มต้นของ Windows", "Padrão do Windows");
    public static string Resolution => Pick("RESOLUTION", "RESOLUCIÓN", "РАЗРЕШЕНИЕ", "RESOLUSI", "ความละเอียด", "RESOLUÇÃO");
    public static string Screen => Pick("DISPLAY MODE", "PANTALLA", "РЕЖИМ ЭКРАНА", "MODE LAYAR", "โหมดหน้าจอ", "TELA");
    // Mesma ordem de Resolution.Modes.
    public static string[] Modes => Pick<string[]>(
        ["Windowed", "Borderless full screen", "Full screen"],
        ["Ventana", "Completa sin bordes", "Pantalla completa"],
        ["В окне", "Полный экран без рамки", "Полный экран"],
        ["Jendela", "Layar penuh tanpa bingkai", "Layar penuh"],
        ["หน้าต่าง", "เต็มจอไร้ขอบ", "เต็มจอ"],
        ["Janela", "Tela cheia sem borda", "Tela cheia"]);

    public static string Difficulty => Pick("DIFFICULTY", "DIFICULTAD", "СЛОЖНОСТЬ", "TINGKAT KESULITAN", "ระดับความยาก", "DIFICULDADE");
    public static string[] Difficulties => Pick<string[]>(
        ["No death", "Easy", "Normal", "Hard", "Very hard"],
        ["Sin morir", "Fácil", "Normal", "Difícil", "Muy difícil"],
        ["Без смерти", "Легко", "Нормально", "Сложно", "Очень сложно"],
        ["Tanpa mati", "Mudah", "Normal", "Sulit", "Sangat sulit"],
        ["ไม่ตาย", "ง่าย", "ปกติ", "ยาก", "ยากมาก"],
        ["Sem morrer", "Fácil", "Normal", "Difícil", "Muito difícil"]);
    public static string Volume => Pick("GAME VOLUME", "VOLUMEN DEL JUEGO", "ГРОМКОСТЬ ИГРЫ", "VOLUME PERMAINAN", "ระดับเสียงเกม", "VOLUME DO JOGO");
    public static string DemoVolume => Pick("DEMO VOLUME", "VOLUMEN DE LA DEMOSTRACIÓN", "ГРОМКОСТЬ ДЕМОНСТРАЦИИ", "VOLUME DEMO", "ระดับเสียงเดโม", "VOLUME DA DEMONSTRAÇÃO");
    public static string FreePlay => "FREE PLAY";
    // Desligado, mostra como colocar ficha: Back no controle ou 5 no teclado.
    public static string[] FreePlayNames => Pick<string[]>(
        ["On", "Off (coin: Back / 5)"],
        ["Sí", "No (ficha: Back / 5)"],
        ["Вкл.", "Выкл. (жетон: Back / 5)"],
        ["Aktif", "Nonaktif (koin: Back / 5)"],
        ["เปิด", "ปิด (หยอดเหรียญ: Back / 5)"],
        ["Ligado", "Desligado (ficha: Back / 5)"]);
    public static string LanguageTitle => Pick("LANGUAGE", "IDIOMA", "ЯЗЫК", "BAHASA", "ภาษา", "IDIOMA");

    public static string Start => Pick("Start game", "Iniciar juego", "Начать игру", "Mulai", "เริ่มเกม", "Iniciar jogo");
    public static string Starting => Pick("Starting...", "Iniciando...", "Запуск...", "Memulai...", "กำลังเริ่ม...", "Iniciando...");

    static string Hint(params string[] parts) => string.Join("     ", parts);
    static string Move => "▲ ▼ " + Pick("move", "mover", "выбор", "pindah", "เลื่อน", "mover");
    static string Exit => "Esc / B " + Pick("close", "cerrar", "закрыть", "tutup", "ปิด", "fechar");
    static string Back => "Esc / B " + Pick("back", "volver", "назад", "kembali", "กลับ", "voltar");
    static string Confirm => "Enter / A " + Pick("confirm", "confirmar", "принять", "konfirmasi", "ยืนยัน", "confirmar");
    static string Choose => Pick("choose", "elegir", "выбрать", "pilih", "เลือก", "escolher");

    public static string ItemHint => Hint(Move, "Enter / A " + Pick("select", "seleccionar", "выбрать", "pilih", "เลือก", "selecionar"), Exit);
    public static string ListHint => Hint("▲ ▼ " + Choose, Confirm, Back);
    public static string TabsHint => Hint("◄ ► " + Pick("change section", "cambiar de sección", "сменить раздел", "ganti bagian", "เปลี่ยนหมวด", "trocar de seção"), Move, Exit);
    public static string AdjustHint => Hint("◄ ► " + Pick("adjust", "ajustar", "изменить", "atur", "ปรับ", "ajustar"), Move, Exit);
    public static string AnywhereHint => Hint("LB RB / Page Up Down: " + Pick("sections", "secciones", "разделы", "bagian", "หมวด", "seções"), "Start / F5: " + Start.ToLowerInvariant());

    public static string Paused => Pick("Game paused", "Juego en pausa", "Игра на паузе", "Permainan dijeda", "หยุดเกมชั่วคราว", "Jogo pausado");
    public static string Leave => Pick("Quit", "Salir", "Выйти", "Keluar", "ออก", "Sair");
    public static string Continue => Pick("Continue", "Continuar", "Продолжить", "Lanjutkan", "เล่นต่อ", "Continuar");
    public static string PauseHint => Hint("◄ ► " + Choose, Confirm, Back);

    public static string CloseFirst(string program) => string.Format(Pick("Close {0} before starting Battle Pod.", "Cierra {0} antes de iniciar Battle Pod.",
        "Закройте {0} перед запуском Battle Pod.", "Tutup {0} sebelum memulai Battle Pod.", "ปิด {0} ก่อนเริ่ม Battle Pod", "Feche {0} antes de iniciar o Battle Pod."), program);
}
