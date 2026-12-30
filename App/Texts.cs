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
    public static string Aspect => Pick("ASPECT RATIO", "RELACIÓN DE ASPECTO", "СООТНОШЕНИЕ СТОРОН", "RASIO ASPEK", "อัตราส่วนภาพ", "PROPORÇÃO");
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
    public static string OperatorMenu => Pick("IN-GAME MENU (L3)", "MENÚ DE LA CABINA (L3)", "МЕНЮ АВТОМАТА (L3)", "MENU KABINET (L3)", "เมนูตู้เกม (L3)", "MENU DO GABINETE (L3)");
    public static string[] OnOff => Pick<string[]>(["On", "Off"], ["Sí", "No"], ["Вкл.", "Выкл."], ["Aktif", "Nonaktif"], ["เปิด", "ปิด"], ["Ligado", "Desligado"]);
    // Desligado, mostra como colocar ficha: o botão escolhido no controle ou 5 no teclado.
    public static string CoinButton { get; set; } = "Back";
    public static string[] FreePlayNames => Pick<string[]>(
        ["On", $"Off (coin: {CoinButton} / 5)"],
        ["Sí", $"No (ficha: {CoinButton} / 5)"],
        ["Вкл.", $"Выкл. (жетон: {CoinButton} / 5)"],
        ["Aktif", $"Nonaktif (koin: {CoinButton} / 5)"],
        ["เปิด", $"ปิด (หยอดเหรียญ: {CoinButton} / 5)"],
        ["Ligado", $"Desligado (ficha: {CoinButton} / 5)"]);

    public static string Controls => Pick("CONTROLS", "CONTROLES", "УПРАВЛЕНИЕ", "KONTROL", "การควบคุม", "CONTROLES");
    // Mesma ordem de Bindings.Keys.
    public static string[] Actions => Pick<string[]>(
        ["Fire", "Secondary weapon", "Change view", "Start", "Coin"],
        ["Disparar", "Arma secundaria", "Cambiar vista", "Iniciar", "Ficha"],
        ["Огонь", "Второе оружие", "Сменить вид", "Старт", "Жетон"],
        ["Tembak", "Senjata sekunder", "Ganti tampilan", "Mulai", "Koin"],
        ["ยิง", "อาวุธรอง", "เปลี่ยนมุมมอง", "เริ่ม", "หยอดเหรียญ"],
        ["Atirar", "Arma secundária", "Mudar visão", "Iniciar", "Ficha"]);
    public static string ControllerType => Pick("CONTROLLER TYPE", "TIPO DE MANDO", "ТИП КОНТРОЛЛЕРА", "JENIS KONTROLER", "ชนิดจอย", "TIPO DE CONTROLE");
    // O HOTAS só foi testado com aparelhos simulados.
    public static string[] ControllerNames(bool found) => ["Xbox", "HOTAS (" + (found ? Pick("experimental", "experimental", "экспериментально", "eksperimental", "ทดลอง", "experimental")
        : Pick("none found", "no encontrado", "не найден", "tidak ditemukan", "ไม่พบ", "não encontrado")) + ")"];
    public static string[] HotasAxes => Pick<string[]>(["Aim sideways", "Aim up / down", "Throttle"], ["Mira horizontal", "Mira vertical", "Acelerador"],
        ["Прицел вбок", "Прицел вверх / вниз", "Тяга"], ["Bidik samping", "Bidik atas / bawah", "Akselerator"], ["เล็งแนวนอน", "เล็งแนวตั้ง", "คันเร่ง"], ["Mira horizontal", "Mira vertical", "Acelerador"]);
    public static string[] HotasPrompts => Pick<string[]>(["Move right and hold...", "Push forward and hold...", "Push all the way forward..."],
        ["Mueve a la derecha y mantén...", "Empuja adelante y mantén...", "Empuja hasta el tope..."],
        ["Вправо и держите...", "Вперёд и держите...", "Вперёд до упора..."],
        ["Gerakkan ke kanan, tahan...", "Dorong ke depan, tahan...", "Dorong penuh ke depan..."],
        ["ดันไปทางขวาค้างไว้...", "ดันไปข้างหน้าค้างไว้...", "ดันไปข้างหน้าจนสุด..."],
        ["Mova à direita e segure...", "Empurre à frente e segure...", "Empurre até o fim..."]);
    public static string HotasHint => Hint(Pick("Use the HOTAS or joystick", "Usa el HOTAS o joystick", "Используйте HOTAS или джойстик", "Gunakan HOTAS atau joystick", "ใช้ HOTAS หรือจอยสติ๊ก", "Use o HOTAS ou joystick"),
        "Esc " + Pick("cancel", "cancelar", "отмена", "batal", "ยกเลิก", "cancelar"));
    public static string Automatic => Pick("Automatic", "Automático", "Авто", "Otomatis", "อัตโนมัติ", "Automático");
    public static string HotasInput(HotasInput input) => (input.Kind == "axis" ? Pick("Axis", "Eje", "Ось", "Sumbu", "แกน", "Eixo") : input.Kind == "hat" ? Pick("Hat", "Cruceta", "Крестовина", "Hat", "แฮต", "Direcional") : Pick("Button", "Botón", "Кнопка", "Tombol", "ปุ่ม", "Botão"))
        + " " + input.Number + input.Direction switch { 1 => " ▲", 2 => " ►", 4 => " ▼", 8 => " ◄", _ => "" };
    public static string ReverseY => Pick("Invert vertical aim", "Invertir mira vertical", "Инверсия по вертикали", "Balik bidikan vertikal", "กลับทิศเล็งแนวตั้ง", "Inverter mira vertical");
    public static string ReverseThrottle => Pick("Invert throttle", "Invertir acelerador", "Инверсия газа", "Balik tuas gas", "กลับทิศคันเร่ง", "Inverter acelerador");
    public static string[] NoYes => Pick<string[]>(["No", "Yes"], ["No", "Sí"], ["Нет", "Да"], ["Tidak", "Ya"], ["ไม่", "ใช่"], ["Não", "Sim"]);
    public static string Restore => Pick("Restore defaults", "Restaurar valores", "Сбросить настройки", "Kembalikan bawaan", "คืนค่าเริ่มต้น", "Restaurar padrão");
    public static string PressButton => Pick("Press a button...", "Pulsa un botón...", "Нажмите кнопку...", "Tekan tombol...", "กดปุ่ม...", "Aperte um botão...");
    public static string CaptureHint => Pick("Press the new button on the controller     Esc cancel", "Pulsa el nuevo botón del mando     Esc cancelar",
        "Нажмите новую кнопку на геймпаде     Esc отмена", "Tekan tombol baru di kontroler     Esc batal", "กดปุ่มใหม่บนจอย     Esc ยกเลิก", "Aperte o novo botão no controle     Esc cancelar");
    public static string LanguageTitle => Pick("LANGUAGE", "IDIOMA", "ЯЗЫК", "BAHASA", "ภาษา", "IDIOMA");

    public static string Start => Pick("Start game", "Iniciar juego", "Начать игру", "Mulai", "เริ่มเกม", "Iniciar jogo");
    public static string Starting => Pick("Starting...", "Iniciando...", "Запуск...", "Memulai...", "กำลังเริ่ม...", "Iniciando...");

    // Aviso no rodapé do menu, em duas linhas.
    public static string[] Legal => Pick<string[]>(
        ["* Unofficial fan project. Star Wars is a trademark of Lucasfilm Ltd., a Disney company.", "Star Wars Battle Pod and its logo belong to Bandai Namco and Lucasfilm."],
        ["* Proyecto de fans no oficial. Star Wars es una marca de Lucasfilm Ltd., empresa de Disney.", "Star Wars Battle Pod y su logotipo pertenecen a Bandai Namco y Lucasfilm."],
        ["* Неофициальный фанатский проект. Star Wars — товарный знак Lucasfilm Ltd., компании Disney.", "Star Wars Battle Pod и его логотип принадлежат Bandai Namco и Lucasfilm."],
        ["* Proyek penggemar tidak resmi. Star Wars adalah merek dagang Lucasfilm Ltd., perusahaan Disney.", "Star Wars Battle Pod dan logonya milik Bandai Namco dan Lucasfilm."],
        ["* โครงการของแฟน ไม่เป็นทางการ Star Wars เป็นเครื่องหมายการค้าของ Lucasfilm Ltd. บริษัทในเครือ Disney", "Star Wars Battle Pod และโลโก้เป็นของ Bandai Namco และ Lucasfilm"],
        ["* Projeto de fã, não oficial. Star Wars é marca da Lucasfilm Ltd., empresa da Disney.", "Star Wars Battle Pod e seu logotipo pertencem à Bandai Namco e à Lucasfilm."]);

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

    // Instalação
    public static string InstallTitle => Pick("INSTALL THE GAME", "INSTALAR EL JUEGO", "УСТАНОВКА ИГРЫ", "PASANG PERMAINAN", "ติดตั้งเกม", "INSTALAR O JOGO");
    public static string InstallHelp => Pick("Choose the game's .zip file, or the folder where it is already extracted. The game will be copied to:",
        "Elige el archivo .zip del juego o la carpeta donde ya está descomprimido. El juego se copiará en:",
        "Выберите .zip-файл игры или папку, где она уже распакована. Игра будет скопирована в:",
        "Pilih file .zip permainan, atau folder tempat permainan sudah diekstrak. Permainan akan disalin ke:",
        "เลือกไฟล์ .zip ของเกม หรือโฟลเดอร์ที่แตกไฟล์ไว้แล้ว เกมจะถูกคัดลอกไปที่:",
        "Escolha o arquivo .zip do jogo ou a pasta onde ele já está descompactado. O jogo será copiado para:");
    public static string PathHint => Pick("Game .zip or folder", "Archivo .zip o carpeta del juego", ".zip или папка игры", "File .zip atau folder permainan", "ไฟล์ .zip หรือโฟลเดอร์ของเกม", "Arquivo .zip ou pasta do jogo");
    public static string PickZip => Pick("Choose .zip file...", "Elegir archivo .zip...", "Выбрать .zip...", "Pilih file .zip...", "เลือกไฟล์ .zip...", "Escolher arquivo .zip...");
    public static string PickFolder => Pick("Choose folder...", "Elegir carpeta...", "Выбрать папку...", "Pilih folder...", "เลือกโฟลเดอร์...", "Escolher pasta...");
    public static string Install => Pick("Install", "Instalar", "Установить", "Pasang", "ติดตั้ง", "Instalar");
    public static string Cancel => Pick("Cancel", "Cancelar", "Отмена", "Batal", "ยกเลิก", "Cancelar");
    public static string InstalledTitle => Pick("INSTALLATION COMPLETE", "INSTALACIÓN COMPLETA", "УСТАНОВКА ЗАВЕРШЕНА", "PEMASANGAN SELESAI", "ติดตั้งเสร็จแล้ว", "INSTALAÇÃO CONCLUÍDA");
    public static string Installed => Pick("The game was copied and no longer needs the original file or folder:", "El juego se copió y ya no necesita el archivo o la carpeta de origen:",
        "Игра скопирована, исходный файл или папка ей больше не нужны:", "Permainan sudah disalin dan tidak lagi memerlukan file atau folder asal:",
        "คัดลอกเกมแล้ว ไม่จำเป็นต้องใช้ไฟล์หรือโฟลเดอร์ต้นทางอีกต่อไป:", "O jogo foi copiado e não precisa mais do arquivo ou da pasta de origem:");
    public static string KeepSource => Pick("You can delete it later to free up space, if you want. Battle Pod will not delete it.", "Puedes eliminarlo después para liberar espacio, si quieres. Battle Pod no lo eliminará.",
        "При желании позже их можно удалить, чтобы освободить место. Battle Pod ничего не удалит.", "Anda dapat menghapusnya nanti untuk mengosongkan ruang, jika mau. Battle Pod tidak akan menghapusnya.",
        "คุณลบได้ภายหลังเพื่อเพิ่มพื้นที่ว่างหากต้องการ Battle Pod จะไม่ลบให้", "Você pode excluir depois para liberar espaço, se quiser. O Battle Pod não vai excluir nada.");
    public static string OpenMenu => Pick("Open menu", "Abrir menú", "Открыть меню", "Buka menu", "เปิดเมนู", "Abrir o menu");
    public static string Checking => Pick("Checking...", "Comprobando...", "Проверка...", "Memeriksa...", "กำลังตรวจสอบ...", "Verificando...");
    public static string Cancelled => Pick("Installation cancelled. The copied files were removed.", "Instalación cancelada. Se eliminaron los archivos copiados.", "Установка отменена. Скопированные файлы удалены.",
        "Pemasangan dibatalkan. File yang disalin telah dihapus.", "ยกเลิกการติดตั้งแล้ว ไฟล์ที่คัดลอกถูกลบออก", "Instalação cancelada. Os arquivos copiados foram removidos.");
    public static string NotFound => Pick("The game was not found there. Launcher\\RSLauncher.exe and the Binaries folder are required.",
        "No se encontró el juego ahí. Se necesitan Launcher\\RSLauncher.exe y la carpeta Binaries.", "Игра там не найдена. Нужны Launcher\\RSLauncher.exe и папка Binaries.",
        "Permainan tidak ditemukan di sana. Diperlukan Launcher\\RSLauncher.exe dan folder Binaries.", "ไม่พบเกมที่นั่น ต้องมี Launcher\\RSLauncher.exe และโฟลเดอร์ Binaries",
        "O jogo não foi encontrado aí. São necessários Launcher\\RSLauncher.exe e a pasta Binaries.");
    public static string NotZip => Pick("This file is not a valid .zip.", "Este archivo no es un .zip válido.", "Это не корректный .zip-файл.", "File ini bukan .zip yang valid.", "ไฟล์นี้ไม่ใช่ .zip ที่ถูกต้อง", "Este arquivo não é um .zip válido.");
    public static string Inside => Pick("BattlePod.exe is inside this folder. Choose another one.", "BattlePod.exe está dentro de esta carpeta. Elige otra.", "BattlePod.exe находится внутри этой папки. Выберите другую.",
        "BattlePod.exe ada di dalam folder ini. Pilih folder lain.", "BattlePod.exe อยู่ในโฟลเดอร์นี้ โปรดเลือกโฟลเดอร์อื่น", "O BattlePod.exe está dentro desta pasta. Escolha outra.");
    static string Gb(long bytes) => (bytes / 1073741824.0).ToString("0.0") + " GB";
    public static string Found(string? version, int count, long size) => (version == GamePackage.Unsupported
        ? string.Format(Pick("Version {0} does not work: it stops at the USB dongle check.", "La versión {0} no funciona: se detiene en la llave USB.",
            "Версия {0} не работает: останавливается на USB-ключе.", "Versi {0} tidak berfungsi: berhenti pada dongle USB.",
            "เวอร์ชัน {0} ใช้งานไม่ได้: หยุดที่ดองเกิล USB", "A versão {0} não funciona: para na chave USB da cabine."), version)
        : version != null
        ? string.Format(Pick("Game found: version {0}.", "Juego encontrado: versión {0}.", "Игра найдена: версия {0}.", "Permainan ditemukan: versi {0}.", "พบเกม: เวอร์ชัน {0}", "Jogo encontrado: versão {0}."), version)
        : Pick("Game found, but not a known version. It may not work.", "Juego encontrado, pero no es una versión conocida. Puede no funcionar.", "Игра найдена, но это неизвестная версия. Она может не работать.",
            "Permainan ditemukan, tetapi versinya tidak dikenal. Mungkin tidak berfungsi.", "พบเกม แต่ไม่รู้จักเวอร์ชันนี้ อาจใช้งานไม่ได้", "Jogo encontrado, mas a versão não é conhecida. Pode não funcionar."))
        + string.Format("\n{0} {1}, {2}", count, Pick("files", "archivos", "файлов", "file", "ไฟล์", "arquivos"), Gb(size));
    public static string Copying(int percent) => Pick("Copying the game...", "Copiando el juego...", "Копирование игры...", "Menyalin permainan...", "กำลังคัดลอกเกม...", "Copiando o jogo...") + $" {percent}%";
    public static string NoSpace(long needed, long free) => string.Format(Pick("Not enough disk space: {0} needed, {1} free.", "No hay espacio suficiente: se necesitan {0}, hay {1} libres.", "Недостаточно места на диске: нужно {0}, свободно {1}.",
        "Ruang disk tidak cukup: perlu {0}, tersedia {1}.", "พื้นที่ดิสก์ไม่พอ: ต้องการ {0} เหลือ {1}", "Falta espaço no disco: são necessários {0}, há {1} livres."), Gb(needed), Gb(free));
    public static string Damaged(string file) => string.Format(Pick("Damaged file: {0}", "Archivo dañado: {0}", "Повреждённый файл: {0}", "File rusak: {0}", "ไฟล์เสียหาย: {0}", "Arquivo danificado: {0}"), file);
    public static string Missing(string components) => string.Format(Pick("The game also needs these Microsoft components, not found on this computer: {0}", "El juego también necesita estos componentes de Microsoft, que no están en este equipo: {0}",
        "Игре также нужны компоненты Microsoft, которых нет на этом компьютере: {0}", "Permainan juga memerlukan komponen Microsoft ini, yang tidak ada di komputer ini: {0}",
        "เกมยังต้องใช้ส่วนประกอบของ Microsoft ที่ไม่พบในเครื่องนี้: {0}", "O jogo também precisa destes componentes da Microsoft, que não estão neste computador: {0}"), components);

    public static string Paused => Pick("Game paused", "Juego en pausa", "Игра на паузе", "Permainan dijeda", "หยุดเกมชั่วคราว", "Jogo pausado");
    public static string Leave => Pick("Quit", "Salir", "Выйти", "Keluar", "ออก", "Sair");
    public static string Continue => Pick("Continue", "Continuar", "Продолжить", "Lanjutkan", "เล่นต่อ", "Continuar");
    public static string PauseHint => Hint("◄ ► " + Choose, Confirm, Back);

    public static string CloseFirst(string program) => string.Format(Pick("Close {0} before starting Battle Pod.", "Cierra {0} antes de iniciar Battle Pod.",
        "Закройте {0} перед запуском Battle Pod.", "Tutup {0} sebelum memulai Battle Pod.", "ปิด {0} ก่อนเริ่ม Battle Pod", "Feche {0} antes de iniciar o Battle Pod."), program);
}
