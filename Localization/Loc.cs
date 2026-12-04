using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace G4meBoost.Localization
{
    public sealed class LocProxy : INotifyPropertyChanged
    {
        public static LocProxy Instance { get; } = new LocProxy();

        private LocProxy()
        {
            Loc.LanguageChanged += () => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        }

        public string this[string key] => Loc.Get(key);

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public static class Loc
    {
        public static event Action? LanguageChanged;

        private static string _lang = "ru";
        public static string Lang
        {
            get => _lang;
            set
            {
                if (_lang == value) return;
                _lang = value;
                LanguageChanged?.Invoke();
            }
        }

        public static void Toggle() => Lang = Lang == "ru" ? "en" : "ru";

        public static string FormatOptimizationsApplied(int count)
        {
            int absCount = Math.Abs(count);
            if (_lang == "ru")
            {
                int rem100 = absCount % 100;
                int rem10 = absCount % 10;
                if (rem100 >= 11 && rem100 <= 19)
                    return $"{count} оптимизаций применено";
                if (rem10 == 1)
                    return $"{count} оптимизация применена";
                if (rem10 >= 2 && rem10 <= 4)
                    return $"{count} оптимизации применены";
                return $"{count} оптимизаций применено";
            }
            return absCount == 1 ? "1 optimization applied" : $"{count} optimizations applied";
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0) bytes = 0;
            const double gb = 1024.0 * 1024.0 * 1024.0;
            const double mb = 1024.0 * 1024.0;
            const double kb = 1024.0;

            if (bytes >= 1024L * 1024L * 1024L)
            {
                double val = bytes / gb;
                string fmt = val < 4.0 ? "0.##" : "0.0";
                return val.ToString(fmt, CultureInfo.InvariantCulture) + (_lang == "ru" ? " ГБ" : " GB");
            }
            if (bytes >= 1024L * 1024L)
            {
                double val = bytes / mb;
                if (Math.Round(val, 0) >= 1024)
                    return (bytes / gb).ToString("0.##", CultureInfo.InvariantCulture) + (_lang == "ru" ? " ГБ" : " GB");
                return val.ToString("0.#", CultureInfo.InvariantCulture) + (_lang == "ru" ? " МБ" : " MB");
            }
            if (bytes >= 1024L)
                return (bytes / kb).ToString("0.#", CultureInfo.InvariantCulture) + (_lang == "ru" ? " КБ" : " KB");
            return $"{bytes}" + (_lang == "ru" ? " Б" : " B");
        }

        private static readonly Dictionary<string, Dictionary<string, string>> S = new()
        {
            // ── App & Window Controls ──
            ["app_title"]           = new() { ["ru"] = "G4meB∞st",                     ["en"] = "G4meB∞st" },
            ["app_version"]         = new() { ["ru"] = "v2.0",                         ["en"] = "v2.0" },
            ["author_badge"]        = new() { ["ru"] = "by h4lfa",                     ["en"] = "by h4lfa" },
            ["win_minimize"]        = new() { ["ru"] = "Свернуть",                     ["en"] = "Minimize" },
            ["win_maximize"]        = new() { ["ru"] = "Развернуть",                   ["en"] = "Maximize" },
            ["win_restore"]         = new() { ["ru"] = "Восстановить",                 ["en"] = "Restore" },
            ["win_close"]           = new() { ["ru"] = "Закрыть",                      ["en"] = "Close" },
            ["gaming_mode"]         = new() { ["ru"] = "ИГРОВОЙ РЕЖИМ",                ["en"] = "GAMING MODE" },
            ["mode_on"]             = new() { ["ru"] = "Активен",                      ["en"] = "Active" },
            ["mode_off"]            = new() { ["ru"] = "Неактивен",                    ["en"] = "Inactive" },
            ["restore_point"]       = new() { ["ru"] = "Создать точку восстановления", ["en"] = "Create restore point" },
            ["restore_creating"]    = new() { ["ru"] = "Создание точки восстановления...", ["en"] = "Creating restore point..." },
            ["restore_created"]     = new() { ["ru"] = "Точка создана ✓",              ["en"] = "Restore point created ✓" },
            ["restore_failed"]      = new() { ["ru"] = "Ошибка создания точки",        ["en"] = "Failed to create restore point" },
            ["status_ready"]        = new() { ["ru"] = "Готов к работе",               ["en"] = "Ready" },
            ["status_applying"]     = new() { ["ru"] = "Применение...",                ["en"] = "Applying..." },
            ["status_reverting"]    = new() { ["ru"] = "Восстановление...",            ["en"] = "Reverting..." },
            ["quick_rollback"]      = new() { ["ru"] = "Быстрый откат",                ["en"] = "Quick rollback" },
            ["reset_stock"]         = new() { ["ru"] = "Сбросить всё в сток",          ["en"] = "Reset all to stock" },
            ["reset_stock_confirm_title"] = new() { ["ru"] = "Сбросить все настройки в сток?", ["en"] = "Reset all settings to stock?" },
            ["reset_stock_confirm_body"]  = new() { ["ru"] = "Все службы, ключи реестра и схема питания будут возвращены к исходным значениям из резервной копии (backup_defaults.json).", ["en"] = "All services, registry keys, and power scheme will be restored to their original pre-tweak values from backup_defaults.json." },
            ["confirm_yes"]         = new() { ["ru"] = "Подтвердить",                  ["en"] = "Confirm" },
            ["confirm_cancel"]      = new() { ["ru"] = "Отмена",                       ["en"] = "Cancel" },
            ["reset_done"]          = new() { ["ru"] = "Настройки возвращены в сток ✓", ["en"] = "Settings reset to stock ✓" },

            // ── Dynamic Reboot Banner (Stage 5.3) ──
            ["reboot_banner_text"]  = new() { ["ru"] = "Изменены системные параметры — для полного применения требуется перезагрузка ПК.", ["en"] = "System parameters modified — a PC reboot is required for full effect." },
            ["reboot_now"]          = new() { ["ru"] = "Перезагрузить сейчас",         ["en"] = "Reboot now" },
            ["reboot_later"]        = new() { ["ru"] = "Позже",                        ["en"] = "Later" },
            ["reboot_confirm_title"]= new() { ["ru"] = "Перезагрузить компьютер сейчас?", ["en"] = "Reboot computer now?" },
            ["reboot_confirm_body"] = new() { ["ru"] = "Сохраните все открытые документы. Компьютер будет перезагружен немедленно.", ["en"] = "Save all open documents. Your PC will restart immediately." },

            // ── Sidebar Categories ──
            ["cat_overview"]   = new() { ["ru"] = "Обзор",         ["en"] = "Overview" },
            ["cat_services"]   = new() { ["ru"] = "Службы",        ["en"] = "Services" },
            ["cat_power"]      = new() { ["ru"] = "Питание",       ["en"] = "Power" },
            ["cat_ram"]        = new() { ["ru"] = "RAM",           ["en"] = "RAM" },
            ["cat_network"]    = new() { ["ru"] = "Сеть",          ["en"] = "Network" },
            ["cat_visual"]     = new() { ["ru"] = "Визуал",        ["en"] = "Visual" },
            ["cat_gamebar"]    = new() { ["ru"] = "Игры",          ["en"] = "Gaming" },
            ["cat_process"]    = new() { ["ru"] = "Процессы",      ["en"] = "Processes" },
            ["cat_automation"] = new() { ["ru"] = "Автоматизация", ["en"] = "Automation" },
            ["cat_settings"]   = new() { ["ru"] = "Настройки",     ["en"] = "Settings" },

            // ── Unified Category Headers & Subtitles ──
            ["hdr_services_t"] = new() { ["ru"] = "Оптимизация служб Windows", ["en"] = "Windows Services Optimization" },
            ["hdr_services_d"] = new() { ["ru"] = "Отключение фоновой телеметрии, индексации и неиспользуемых служб для освобождения ресурсов ПК.", ["en"] = "Disable background telemetry, file indexing, and unused services to free system resources." },
            ["hdr_network_t"]  = new() { ["ru"] = "Сетевые оптимизации и задержки", ["en"] = "Network & Latency Optimization" },
            ["hdr_network_d"]  = new() { ["ru"] = "Снижение сетевого пинга, отключение буферизации мелких пакетов и снятие троттлинга трафика.", ["en"] = "Reduce network ping, disable small-packet batching, and remove multimedia bandwidth throttling." },
            ["hdr_visual_t"]   = new() { ["ru"] = "Визуальные эффекты интерфейса", ["en"] = "Visual Effects & UI Responsiveness" },
            ["hdr_visual_d"]   = new() { ["ru"] = "Отключение ресурсоёмких анимаций, размытия и теней окон для снижения нагрузки на DWM и GPU.", ["en"] = "Disable heavy animations, acrylic blur, and window shadows to lower DWM and GPU overhead." },
            ["hdr_gamebar_t"]  = new() { ["ru"] = "Игровые параметры и точность ввода", ["en"] = "Gaming & Raw Input Tweaks" },
            ["hdr_gamebar_d"]  = new() { ["ru"] = "Отключение фоновой записи DVR, оверлеев Xbox, акселерации мыши и системных перехватов клавиш.", ["en"] = "Disable background DVR recording, Xbox overlays, mouse acceleration, and sticky key popups." },
            ["hdr_process_t"]  = new() { ["ru"] = "Процессы и планировщик оборудования", ["en"] = "Processes & Hardware Scheduler" },
            ["hdr_process_d"]  = new() { ["ru"] = "Приоритеты CPU/GPU, глобальное разрешение системного таймера, аппаратное планирование HAGS и ядра CPU.", ["en"] = "Configure CPU/GPU priorities, global system timer resolution, HAGS, and CPU core parking." },

            // ── Overview & Presets (Stage 3 & 5.2) ──
            ["overview_hero_desc"]  = new() { ["ru"] = "Активирует максимальную схему питания, оптимизирует сетевые задержки, отключает фоновые службы и очищает память.", ["en"] = "Activates high performance power plan, optimizes network latency, disables background telemetry, and frees memory." },
            ["presets_title"]       = new() { ["ru"] = "Профили оптимизации",          ["en"] = "Optimization Presets" },
            ["preset_safe"]         = new() { ["ru"] = "Безопасный",                   ["en"] = "Safe" },
            ["preset_safe_d"]       = new() { ["ru"] = "Телеметрия, Game DVR, лишние службы (поиск и визуал не трогает)", ["en"] = "Telemetry, Game DVR, unused services (keeps Search & visual effects)" },
            ["preset_esports"]      = new() { ["ru"] = "Максимальный FPS (Киберспорт)",["en"] = "Max FPS (Esports)" },
            ["preset_esports_d"]    = new() { ["ru"] = "Все твики производительности, сеть, Ultimate Power и минимум задержек", ["en"] = "All performance tweaks, network, Ultimate Power, and lowest latency" },
            ["preset_custom"]       = new() { ["ru"] = "Пользовательский",             ["en"] = "Custom" },
            ["preset_custom_d"]     = new() { ["ru"] = "Активируется автоматически при ручном изменении твиков", ["en"] = "Activated automatically when individual tweaks are customized" },
            ["profile_export"]      = new() { ["ru"] = "Экспорт .json",                ["en"] = "Export .json" },
            ["profile_import"]      = new() { ["ru"] = "Импорт .json",                 ["en"] = "Import .json" },
            ["profile_exported"]    = new() { ["ru"] = "Профиль экспортирован ✓",      ["en"] = "Profile exported ✓" },
            ["profile_imported"]    = new() { ["ru"] = "Профиль применён ✓",           ["en"] = "Profile applied ✓" },
            ["preset_active_tag"]   = new() { ["ru"] = "АКТИВЕН",                     ["en"] = "ACTIVE" },

            // ── Hardware & Telemetry (Stage 3) ──
            ["hw_title"]            = new() { ["ru"] = "Конфигурация ПК",              ["en"] = "PC Hardware" },
            ["hw_cpu"]              = new() { ["ru"] = "Процессор",                    ["en"] = "Processor" },
            ["hw_gpu"]              = new() { ["ru"] = "Видеокарта",                   ["en"] = "Graphics" },
            ["hw_ram"]              = new() { ["ru"] = "Оперативная память",           ["en"] = "Memory (RAM)" },
            ["hw_os"]               = new() { ["ru"] = "Операционная система",         ["en"] = "Operating System" },
            ["hw_power"]            = new() { ["ru"] = "Схема питания",                ["en"] = "Power Scheme" },
            ["hw_cores_fmt"]        = new() { ["ru"] = "{0} ядер / {1} потоков",       ["en"] = "{0} cores / {1} threads" },
            ["hw_vram_fmt"]         = new() { ["ru"] = "Видеопамять: {0}",             ["en"] = "VRAM: {0}" },
            ["hw_ram_usable_fmt"]   = new() { ["ru"] = "{0} (доступно {1})",           ["en"] = "{0} ({1} usable)" },
            ["tel_title"]           = new() { ["ru"] = "Мониторинг ресурсов",          ["en"] = "Resource Monitor" },
            ["tel_paused_note"]     = new() { ["ru"] = "Пауза в фоне: 0% нагрузки",    ["en"] = "Paused in background: 0% load" },
            ["tel_cpu_load"]        = new() { ["ru"] = "Загрузка CPU",                 ["en"] = "CPU Load" },
            ["tel_ram_usage"]       = new() { ["ru"] = "Использование RAM",            ["en"] = "RAM Usage" },
            ["ram_seg_title"]       = new() { ["ru"] = "Распределение оперативной памяти", ["en"] = "Memory Distribution" },
            ["ram_seg_apps"]        = new() { ["ru"] = "Приложения",                   ["en"] = "In Use (Apps)" },
            ["ram_seg_standby"]     = new() { ["ru"] = "Standby-кэш",                  ["en"] = "Standby Cache" },
            ["ram_seg_free"]        = new() { ["ru"] = "Свободно",                     ["en"] = "Free" },

            // ── Tags & Tooltips (Stage 4) ──
            ["tag_fps"]             = new() { ["ru"] = "+FPS",                         ["en"] = "+FPS" },
            ["tag_input_lag"]       = new() { ["ru"] = "-Input Lag",                   ["en"] = "-Input Lag" },
            ["tag_ram"]             = new() { ["ru"] = "+RAM",                         ["en"] = "+RAM" },
            ["tag_cpu"]             = new() { ["ru"] = "-CPU",                         ["en"] = "-CPU" },
            ["tag_net"]             = new() { ["ru"] = "-Сеть",                        ["en"] = "-Network" },
            ["tag_safe"]            = new() { ["ru"] = "Безопасно",                    ["en"] = "Safe" },
            ["tag_caution"]         = new() { ["ru"] = "Осторожно",                    ["en"] = "Caution" },
            ["tag_reboot"]          = new() { ["ru"] = "↻ Нужен ребут",                ["en"] = "↻ Reboot required" },
            ["tip_what"]            = new() { ["ru"] = "Что делает:",                  ["en"] = "What it does:" },
            ["tip_why"]             = new() { ["ru"] = "Польза в играх:",              ["en"] = "Gaming benefit:" },
            ["tip_side"]            = new() { ["ru"] = "Побочные эффекты:",            ["en"] = "Side effects:" },

            // ── Services ──
            ["svc_sysmain"]         = new() { ["ru"] = "Отключить SysMain (Superfetch)",     ["en"] = "Disable SysMain (Superfetch)" },
            ["svc_sysmain_d"]       = new() { ["ru"] = "Кеширование приложений • тратит RAM", ["en"] = "App caching in background • uses RAM" },
            ["svc_sysmain_w"]       = new() { ["ru"] = "Останавливает службу SysMain и переводит её тип запуска в Disabled.", ["en"] = "Stops SysMain service and sets startup type to Disabled." },
            ["svc_sysmain_y"]       = new() { ["ru"] = "Освобождает ОЗУ и устраняет фоновые обращения к диску во время игры.", ["en"] = "Frees RAM and eliminates random disk I/O spikes during gameplay." },
            ["svc_sysmain_s"]       = new() { ["ru"] = "Холодный запуск редких офисных программ может стать на долю секунды медленнее.", ["en"] = "Cold launch of rarely used desktop apps may be slightly slower." },

            ["svc_wsearch"]         = new() { ["ru"] = "Отключить Windows Search",           ["en"] = "Disable Windows Search" },
            ["svc_wsearch_d"]       = new() { ["ru"] = "Индексирование файлов • нагрузка на диск", ["en"] = "File indexing • background disk I/O" },
            ["svc_wsearch_w"]       = new() { ["ru"] = "Отключает службу индексирования файлов WSearch.", ["en"] = "Disables the WSearch background file indexing service." },
            ["svc_wsearch_y"]       = new() { ["ru"] = "Убирает периодические скачки нагрузки на SSD/HDD и CPU в играх.", ["en"] = "Prevents sudden SSD/HDD and CPU indexing spikes in games." },
            ["svc_wsearch_s"]       = new() { ["ru"] = "Поиск файлов через меню «Пуск» и Проводник будет работать медленнее.", ["en"] = "Searching files in Start Menu and File Explorer will be slower." },

            ["svc_diagtrack"]       = new() { ["ru"] = "Отключить Телеметрию (DiagTrack)",   ["en"] = "Disable Telemetry (DiagTrack)" },
            ["svc_diagtrack_d"]     = new() { ["ru"] = "Сбор данных Microsoft • CPU и сеть", ["en"] = "Microsoft data collection • CPU & network" },
            ["svc_diagtrack_w"]     = new() { ["ru"] = "Останавливает и отключает службу диагностики DiagTrack.", ["en"] = "Stops and disables the Connected User Experiences and Telemetry service." },
            ["svc_diagtrack_y"]     = new() { ["ru"] = "Снижает фоновое потребление CPU, памяти и случайный сетевой трафик.", ["en"] = "Reduces background CPU, RAM usage, and silent telemetry uploads." },
            ["svc_diagtrack_s"]     = new() { ["ru"] = "Нет заметных побочных эффектов для игр и повседневных задач.", ["en"] = "No noticeable side effects for gaming or daily tasks." },

            ["svc_dmwappush"]       = new() { ["ru"] = "Отключить Push-уведомления WAP",     ["en"] = "Disable WAP Push Messaging" },
            ["svc_dmwappush_d"]     = new() { ["ru"] = "Маршрутизация push-сообщений",       ["en"] = "Push message routing service" },
            ["svc_dmwappush_w"]     = new() { ["ru"] = "Отключает службу dmwappushservice (маршрутизация телеметрии/WAP).", ["en"] = "Disables dmwappushservice used for telemetry/push routing." },
            ["svc_dmwappush_y"]     = new() { ["ru"] = "Убирает лишний фоновый процесс, связанный с телеметрией.", ["en"] = "Removes an unnecessary background telemetry helper service." },
            ["svc_dmwappush_s"]     = new() { ["ru"] = "Побочных эффектов для настольных ПК нет.", ["en"] = "No side effects on desktop PCs." },

            ["svc_wersvc"]          = new() { ["ru"] = "Отключить Отчёты об ошибках",        ["en"] = "Disable Error Reporting (WerSvc)" },
            ["svc_wersvc_d"]        = new() { ["ru"] = "Сбор и отправка отчётов об ошибках",  ["en"] = "Collects and uploads error telemetry" },
            ["svc_wersvc_w"]        = new() { ["ru"] = "Отключает службу Windows Error Reporting (WerSvc).", ["en"] = "Disables the Windows Error Reporting service (WerSvc)." },
            ["svc_wersvc_y"]        = new() { ["ru"] = "Исключает зависания при закрытии процессов и экономит ресурсы.", ["en"] = "Prevents hangs when closing crashed apps and saves background resources." },
            ["svc_wersvc_s"]        = new() { ["ru"] = "Дампы сбоев программ не будут автоматически отправляться в Microsoft.", ["en"] = "App crash reports will no longer be uploaded to Microsoft." },

            ["svc_mapsbroker"]      = new() { ["ru"] = "Отключить Менеджер карт",            ["en"] = "Disable Maps Manager (MapsBroker)" },
            ["svc_mapsbroker_d"]    = new() { ["ru"] = "Загруженные карты • фоновые обновления", ["en"] = "Downloaded maps • background updates" },
            ["svc_mapsbroker_w"]    = new() { ["ru"] = "Отключает службу MapsBroker для работы с оффлайн-картами Windows.", ["en"] = "Disables MapsBroker service for Windows offline maps." },
            ["svc_mapsbroker_y"]    = new() { ["ru"] = "Освобождает память от службы, ненужной на игровом ПК.", ["en"] = "Frees memory from a service rarely needed on gaming PCs." },
            ["svc_mapsbroker_s"]    = new() { ["ru"] = "Не будут обновляться оффлайн-карты в стандартном приложении «Карты».", ["en"] = "Offline maps in the built-in Windows Maps app won't auto-update." },

            ["svc_fax"]             = new() { ["ru"] = "Отключить службу Факс",              ["en"] = "Disable Fax Service" },
            ["svc_fax_d"]           = new() { ["ru"] = "Неиспользуемая служба отправки факсов", ["en"] = "Unused fax sending service" },
            ["svc_fax_w"]           = new() { ["ru"] = "Отключает устаревшую системную службу факсимильной связи.", ["en"] = "Disables the legacy Windows Fax service." },
            ["svc_fax_y"]           = new() { ["ru"] = "Очищает список активных служб системы.", ["en"] = "Reduces system service overhead." },
            ["svc_fax_s"]           = new() { ["ru"] = "Нельзя будет отправлять факсы через модем Windows.", ["en"] = "Windows Fax modem functionality will be disabled." },

            // ── Power Plans ──
            ["pwr_title"]           = new() { ["ru"] = "Схемы электропитания",                ["en"] = "Power Schemes" },
            ["pwr_desc"]            = new() { ["ru"] = "Выберите активную схему управления питанием процессора и компонентов.", ["en"] = "Select the active CPU and hardware power management scheme." },
            ["pwr_balanced"]        = new() { ["ru"] = "Сбалансированная",                   ["en"] = "Balanced" },
            ["pwr_balanced_d"]      = new() { ["ru"] = "Стандартный план Windows для безопасного отката и умеренного энергопотребления", ["en"] = "Default Windows plan for safe rollback and moderate power usage" },
            ["pwr_high"]            = new() { ["ru"] = "Высокая производительность",         ["en"] = "High Performance" },
            ["pwr_high_d"]          = new() { ["ru"] = "Максимальная частота CPU, отключение спящего режима дисков и энергосбережения", ["en"] = "Maximum CPU clock, disabled disk sleep and energy throttling" },
            ["pwr_ultimate"]        = new() { ["ru"] = "Максимальная производительность",    ["en"] = "Ultimate Performance" },
            ["pwr_ultimate_d"]      = new() { ["ru"] = "Разблокирует скрытый план Windows с нулевыми задержками микро-управления питанием", ["en"] = "Unlocks hidden Windows scheme removing all power-management latencies" },
            ["pwr_active_tag"]      = new() { ["ru"] = "АКТИВНА",                            ["en"] = "ACTIVE" },
            ["pwr_err_s0ix"]        = new() { ["ru"] = "⚠️ Схема недоступна: ноутбук использует Modern Standby (S0ix) — Windows блокирует смену схемы", ["en"] = "⚠️ Scheme unavailable: Modern Standby (S0ix) blocks legacy power plans on this PC" },
            ["pwr_err_failed"]      = new() { ["ru"] = "⚠️ Windows отклонила переключение схемы питания", ["en"] = "⚠️ Windows rejected switching power scheme" },
            ["pwr_preset_s0ix_note"]= new() { ["ru"] = "Профиль применён ✓ (Схема питания удерживается Windows из-за Modern Standby S0ix)", ["en"] = "Profile applied ✓ (Power scheme locked to Balanced by Modern Standby S0ix)" },
            ["pwr_s0ix_overlay_ok"] = new() { ["ru"] = "Активирован режим питания Windows 11 (S0ix Overlay): {0} ✓", ["en"] = "Windows 11 Power Mode activated (S0ix Overlay): {0} ✓" },
            ["pwr_s0ix_tag"]        = new() { ["ru"] = "{0} (S0ix)",                   ["en"] = "{0} (S0ix)" },

            // ── RAM ──
            ["ram_title"]           = new() { ["ru"] = "Очистка оперативной памяти и диска",  ["en"] = "Memory & Disk Cleaners" },
            ["ram_subdesc"]         = new() { ["ru"] = "Быстрое освобождение зарезервированной памяти, рабочих наборов процессов и очистка временных файлов.", ["en"] = "Quickly release standby memory, trim working sets, and remove temporary cache files." },
            ["ram_action_clean"]    = new() { ["ru"] = "Очистить",                           ["en"] = "Clean" },
            ["ram_action_running"]  = new() { ["ru"] = "Очистка...",                         ["en"] = "Cleaning..." },
            ["ram_standby"]         = new() { ["ru"] = "Очистить Standby-память",             ["en"] = "Clear Standby Memory" },
            ["ram_standby_d"]       = new() { ["ru"] = "Сбрасывает зарезервированные страницы ОЗУ через системный вызов NtSetSystemInformation", ["en"] = "Purges reserved standby memory pages via NtSetSystemInformation" },
            ["ram_standby_done"]    = new() { ["ru"] = "Standby-память очищена ✓",           ["en"] = "Standby memory cleared ✓" },
            ["ram_temp"]            = new() { ["ru"] = "Очистить временные файлы",           ["en"] = "Clear Temporary Files" },
            ["ram_temp_d"]          = new() { ["ru"] = "Удаляет временный мусор и кеши из папок %TEMP% и Windows\\Temp", ["en"] = "Deletes temporary cache files from %TEMP% and Windows\\Temp" },
            ["ram_temp_done"]       = new() { ["ru"] = "Освобождено {0} ✓",                  ["en"] = "Freed {0} ✓" },
            ["ram_dns"]             = new() { ["ru"] = "Очистить кеш DNS",                   ["en"] = "Flush DNS Cache" },
            ["ram_dns_d"]           = new() { ["ru"] = "Сбрасывает системный кеш сопоставления DNS-запросов", ["en"] = "Flushes system DNS resolver cache" },
            ["ram_dns_done"]        = new() { ["ru"] = "Кеш DNS сброшен ✓",                  ["en"] = "DNS cache flushed ✓" },
            ["ram_autoclean"]       = new() { ["ru"] = "Автоматически очищать память при включении Игрового режима", ["en"] = "Auto-clean memory when Gaming Mode is enabled" },
            ["ram_autoclean_d"]     = new() { ["ru"] = "Очистка standby-листа, рабочих наборов процессов и DNS при активации буста", ["en"] = "Purge standby list, process working sets and DNS on boost toggle" },

            // ── Network ──
            ["net_nagle"]           = new() { ["ru"] = "Отключить алгоритм Nagle",           ["en"] = "Disable Nagle's Algorithm" },
            ["net_nagle_d"]         = new() { ["ru"] = "TcpNoDelay: убирает задержку отправки мелких сетевых пакетов в играх", ["en"] = "TcpNoDelay: removes small packet batching latency in games" },
            ["net_nagle_w"]         = new() { ["ru"] = "Записывает TcpNoDelay=1 в параметры активных сетевых интерфейсов.", ["en"] = "Sets TcpNoDelay=1 on active network adapter registry keys." },
            ["net_nagle_y"]         = new() { ["ru"] = "Снижает пинг и задержку отклика в онлайн-шутерах и MMO.", ["en"] = "Reduces network packet delay in online shooters and MMOs." },
            ["net_nagle_s"]         = new() { ["ru"] = "Для применения в ОС требуется перезагрузка или сброс адаптера.", ["en"] = "Requires a reboot or adapter reset to take full effect." },

            ["net_throttle"]        = new() { ["ru"] = "Отключить троттлинг сети",           ["en"] = "Disable Network Throttling" },
            ["net_throttle_d"]      = new() { ["ru"] = "Снимает ограничение пропускной способности мультимедиа (NetworkThrottlingIndex)", ["en"] = "Removes multimedia network bandwidth cap (NetworkThrottlingIndex)" },
            ["net_throttle_w"]      = new() { ["ru"] = "Меняет NetworkThrottlingIndex на 0xFFFFFFFF в SystemProfile.", ["en"] = "Sets NetworkThrottlingIndex to 0xFFFFFFFF in Multimedia SystemProfile." },
            ["net_throttle_y"]      = new() { ["ru"] = "Устраняет искусственное торможение пакетов Windows при воспроизведении звука/видео.", ["en"] = "Removes artificial Windows packet throttling during multimedia playback." },
            ["net_throttle_s"]      = new() { ["ru"] = "Может незначительно снизить скорость копирования файлов при высокой нагрузке на CPU.", ["en"] = "May slightly affect bulk network transfers under extreme CPU load." },

            ["net_tcpack"]          = new() { ["ru"] = "Мгновенное TCP-подтверждение",       ["en"] = "Instant TCP Acknowledgement" },
            ["net_tcpack_d"]        = new() { ["ru"] = "TcpAckFrequency = 1: отправка подтверждения без ожидания таймера", ["en"] = "TcpAckFrequency = 1: immediate packet acknowledgement" },
            ["net_tcpack_w"]        = new() { ["ru"] = "Устанавливает TcpAckFrequency=1 в ветке Tcpip\\Parameters\\Interfaces.", ["en"] = "Sets TcpAckFrequency=1 under Tcpip\\Parameters\\Interfaces." },
            ["net_tcpack_y"]        = new() { ["ru"] = "Ускоряет подтверждение TCP-пакетов в играх, использующих TCP-соединение.", ["en"] = "Speeds up TCP ACK responses in games relying on TCP sockets." },
            ["net_tcpack_s"]        = new() { ["ru"] = "Требует перезагрузки ПК; слегка повышает служебный трафик.", ["en"] = "Requires PC reboot; slightly increases ACK packet count." },

            // ── Visual ──
            ["vis_animations"]      = new() { ["ru"] = "Отключить анимации окон и меню",     ["en"] = "Disable Window & Menu Animations" },
            ["vis_animations_d"]    = new() { ["ru"] = "Убирает анимации открытия окон, подсказок и задержку контекстного меню", ["en"] = "Removes animations for opening windows, tooltips and menu delay" },
            ["vis_animations_w"]    = new() { ["ru"] = "Отключает TaskbarAnimations, MenuShowDelay=0 и VisualFXSetting=2.", ["en"] = "Sets TaskbarAnimations=0, MenuShowDelay=0 and VisualFXSetting=2." },
            ["vis_animations_y"]    = new() { ["ru"] = "Мгновенный отклик интерфейса Windows и меньше работы для DWM.", ["en"] = "Instant Windows UI responsiveness and lower DWM overhead." },
            ["vis_animations_s"]    = new() { ["ru"] = "Окна и меню будут открываться резко без плавных переходов.", ["en"] = "Windows and menus will open instantly without smooth transitions." },

            ["vis_transparency"]    = new() { ["ru"] = "Отключить прозрачность интерфейса",  ["en"] = "Disable UI Transparency" },
            ["vis_transparency_d"]  = new() { ["ru"] = "Отключает эффекты прозрачности (Mica/Acrylic) для снижения нагрузки на GPU", ["en"] = "Disables Mica/Acrylic transparency effects to reduce GPU load" },
            ["vis_transparency_w"]  = new() { ["ru"] = "Устанавливает EnableTransparency=0 в Personalize.", ["en"] = "Sets EnableTransparency=0 in Themes\\Personalize." },
            ["vis_transparency_y"]  = new() { ["ru"] = "Экономит ресурсы видеокарты и видеопамять, особенно на ноутбуках.", ["en"] = "Saves GPU cycles and VRAM, especially noticeable on integrated GPUs." },
            ["vis_transparency_s"]  = new() { ["ru"] = "Панель задач и меню «Пуск» станут непрозрачными.", ["en"] = "Taskbar and Start Menu lose blur/acrylic transparency." },

            ["vis_shadows"]         = new() { ["ru"] = "Отключить тени окон",                ["en"] = "Disable Window Drop Shadows" },
            ["vis_shadows_d"]       = new() { ["ru"] = "Убирает тени под окнами на рабочем столе", ["en"] = "Removes window drop shadows on desktop" },
            ["vis_shadows_w"]       = new() { ["ru"] = "Отключает ListviewShadow и EnableAeroPeek в DWM.", ["en"] = "Disables ListviewShadow and EnableAeroPeek in DWM." },
            ["vis_shadows_y"]       = new() { ["ru"] = "Снижает накладные расходы композитора окон при Alt+Tab.", ["en"] = "Reduces DWM window composition overhead during Alt+Tab." },
            ["vis_shadows_s"]       = new() { ["ru"] = "Окна рабочего стола выглядят плоскими без теней.", ["en"] = "Desktop windows appear flat without drop shadows." },

            // ── Game Bar & Gaming (including new Stage 5.5 tweaks) ──
            ["gb_bar"]              = new() { ["ru"] = "Отключить Xbox Game Bar",            ["en"] = "Disable Xbox Game Bar" },
            ["gb_bar_d"]            = new() { ["ru"] = "Оверлей Xbox Game Bar • потребляет системные ресурсы", ["en"] = "Xbox Game Bar overlay • consumes RAM and background GPU" },
            ["gb_bar_w"]            = new() { ["ru"] = "Отключает оверлей Game Bar и политику AllowGameDVR.", ["en"] = "Disables Game Bar overlay and AllowGameDVR policy." },
            ["gb_bar_y"]            = new() { ["ru"] = "Освобождает ОЗУ, убирает лишние хуки поверх DirectX/Vulkan игр.", ["en"] = "Frees RAM and removes overlay hooks over DirectX/Vulkan games." },
            ["gb_bar_s"]            = new() { ["ru"] = "Не будет работать оверлей Win+G для Xbox.", ["en"] = "Win+G Xbox overlay shortcut will stop opening." },

            ["gb_dvr"]              = new() { ["ru"] = "Отключить Game DVR",                 ["en"] = "Disable Game DVR" },
            ["gb_dvr_d"]            = new() { ["ru"] = "Фоновая видеозапись геймплея • снижает нагрузку на энкодер видеокарты", ["en"] = "Background gameplay recording • reduces GPU encoder load" },
            ["gb_dvr_w"]            = new() { ["ru"] = "Отключает GameDVR_Enabled в System\\GameConfigStore.", ["en"] = "Disables GameDVR_Enabled under System\\GameConfigStore." },
            ["gb_dvr_y"]            = new() { ["ru"] = "Убирает постоянную фоновую запись буфера экрана (повышает FPS и плавность).", ["en"] = "Stops constant background screen buffer capture, boosting FPS stability." },
            ["gb_dvr_s"]            = new() { ["ru"] = "Встроенная запись клипов через Windows станет недоступна (OBS/ShadowPlay работают).", ["en"] = "Built-in Windows clip recording is disabled (OBS/ShadowPlay unaffected)." },

            ["gb_fullscreen"]       = new() { ["ru"] = "Отключить оптимизацию полноэкранного режима", ["en"] = "Disable Fullscreen Optimizations" },
            ["gb_fullscreen_d"]     = new() { ["ru"] = "FSE: принудительное отключение гибридной оптимизации Windows для полноэкранных игр", ["en"] = "FSE: forces true exclusive fullscreen over Windows hybrid presentation" },
            ["gb_fullscreen_w"]     = new() { ["ru"] = "Выставляет GameDVR_FSEBehaviorMode=2 и DXGIHonorFSEWindowsCompatible=1.", ["en"] = "Sets GameDVR_FSEBehaviorMode=2 and DXGIHonorFSEWindowsCompatible=1." },
            ["gb_fullscreen_y"]     = new() { ["ru"] = "Снижает инпут-лаг в старых DirectX 9/11 играх за счёт обхода DWM.", ["en"] = "Lowers input lag in legacy DX9/DX11 titles by bypassing DWM composition." },
            ["gb_fullscreen_s"]     = new() { ["ru"] = "В новых играх на DX12 отключение FSE может замедлить Alt+Tab или снизить плавность.", ["en"] = "In modern DX12 games, disabling FSE may slow Alt+Tab or reduce frame pacing." },

            ["gb_tips"]             = new() { ["ru"] = "Отключить подсказки Game Bar",       ["en"] = "Disable Game Bar Tips" },
            ["gb_tips_d"]           = new() { ["ru"] = "Всплывающие панели при запуске игр",   ["en"] = "Pop-up notifications when launching games" },
            ["gb_tips_w"]           = new() { ["ru"] = "Отключает ShowStartupPanel в настройках GameBar.", ["en"] = "Sets ShowStartupPanel=0 in GameBar settings." },
            ["gb_tips_y"]           = new() { ["ru"] = "Убирает всплывающие баннеры при старте игры.", ["en"] = "Eliminates annoying pop-up banners when launching games." },
            ["gb_tips_s"]           = new() { ["ru"] = "Побочных эффектов нет.", ["en"] = "No side effects." },

            ["gb_mouse_accel"]      = new() { ["ru"] = "Отключить акселерацию мыши",          ["en"] = "Disable Mouse Acceleration" },
            ["gb_mouse_accel_d"]    = new() { ["ru"] = "Убирает «Повышенную точность указателя» (1:1 Raw ввод в Windows)", ["en"] = "Disables Enhance Pointer Precision for linear 1:1 mouse movement" },
            ["gb_mouse_accel_w"]    = new() { ["ru"] = "Выставляет MouseSpeed=0, Threshold=0 в реестре и применяет через SystemParametersInfo.", ["en"] = "Sets MouseSpeed=0 and applies immediately via SystemParametersInfo." },
            ["gb_mouse_accel_y"]    = new() { ["ru"] = "Критически важно для стабильного аима и мышечной памяти в шутерах.", ["en"] = "Essential for consistent muscle memory and aim precision in shooters." },
            ["gb_mouse_accel_s"]    = new() { ["ru"] = "Движение курсора на рабочем столе станет строго линейным.", ["en"] = "Desktop cursor movement becomes strictly linear without speed boost." },

            ["gb_sticky_keys"]      = new() { ["ru"] = "Отключить залипание клавиш",          ["en"] = "Disable Sticky & Filter Keys" },
            ["gb_sticky_keys_d"]    = new() { ["ru"] = "Блокирует системное окно при 5-кратном нажатии Shift и фильтр клавиш", ["en"] = "Prevents Sticky Keys popup on 5x Shift presses and Filter Keys dialog" },
            ["gb_sticky_keys_w"]    = new() { ["ru"] = "Отключает флаги StickyKeys, FilterKeys и ToggleKeys в Accessibility.", ["en"] = "Disables StickyKeys, FilterKeys, and ToggleKeys flags in Accessibility." },
            ["gb_sticky_keys_y"]    = new() { ["ru"] = "Игра не свернётся из-за случайного многократного нажатия Shift или Ctrl.", ["en"] = "Games will never minimize due to rapid Shift presses." },
            ["gb_sticky_keys_s"]    = new() { ["ru"] = "Отключает функции спец. возможностей клавиатуры.", ["en"] = "Disables Windows keyboard accessibility shortcuts." },

            // ── Process Priority & Hardware Tuning (including Stage 5.5 tweaks) ──
            ["proc_priority"]       = new() { ["ru"] = "Игровой приоритет CPU",              ["en"] = "Gaming CPU Priority" },
            ["proc_priority_d"]     = new() { ["ru"] = "Повышает приоритет игровых процессов в мультимедийном планировщике", ["en"] = "Raises game process priority in multimedia scheduler" },
            ["proc_priority_w"]     = new() { ["ru"] = "Устанавливает Priority=6, Scheduling Category=High и SystemResponsiveness=0 в планировщике MMCSS.", ["en"] = "Sets Priority=6, Scheduling Category=High, and SystemResponsiveness=0 in MMCSS." },
            ["proc_priority_y"]     = new() { ["ru"] = "Планировщик Windows отдаёт играм больше процессорного времени при конкуренции с фоном.", ["en"] = "Windows scheduler allocates more CPU slices to games over background apps." },
            ["proc_priority_s"]     = new() { ["ru"] = "При 100% загрузке CPU игрой фоновые программы (браузер) могут слегка подтормаживать.", ["en"] = "At 100% CPU usage, background apps like browsers may feel slightly slower." },

            ["proc_gpu"]            = new() { ["ru"] = "Максимальный приоритет GPU",         ["en"] = "Maximum GPU Priority" },
            ["proc_gpu_d"]          = new() { ["ru"] = "Приоритет GPU 8 в SystemProfile для игр", ["en"] = "GPU Priority 8 in SystemProfile for gaming tasks" },
            ["proc_gpu_w"]          = new() { ["ru"] = "Устанавливает GPU Priority = 8 в ветке Multimedia\\SystemProfile\\Tasks\\Games.", ["en"] = "Sets GPU Priority = 8 in Multimedia\\SystemProfile\\Tasks\\Games." },
            ["proc_gpu_y"]          = new() { ["ru"] = "Уменьшает задержки очередей команд видеокарты в загруженных сценах.", ["en"] = "Prioritizes GPU command queues for games in heavy scenes." },
            ["proc_gpu_s"]          = new() { ["ru"] = "Безопасно для всех видеокарт.", ["en"] = "Safe for all GPUs." },

            ["proc_timer"]          = new() { ["ru"] = "Высокое разрешение таймера",         ["en"] = "High Resolution Timer" },
            ["proc_timer_d"]        = new() { ["ru"] = "Включает глобальное высокое разрешение системного таймера Windows (0.5 мс)", ["en"] = "Enables global high-resolution Windows system timer (0.5 ms)" },
            ["proc_timer_w"]        = new() { ["ru"] = "Устанавливает GlobalTimerResolutionRequests=1 в ядре Windows и запрашивает интервал 0.5 мс через NtSetTimerResolution.", ["en"] = "Sets GlobalTimerResolutionRequests=1 in Session Manager\\kernel and requests 0.5 ms timer interval via NtSetTimerResolution." },
            ["proc_timer_y"]        = new() { ["ru"] = "Улучшает стабильность времени кадра (frametime) и снижает микрофризы.", ["en"] = "Improves frametime consistency and reduces micro-stutters." },
            ["proc_timer_s"]        = new() { ["ru"] = "Требуется перезагрузка ПК; на ноутбуках от батареи может слегка ускорить разряд.", ["en"] = "Requires PC reboot; on laptops on battery, may slightly increase power draw." },

            ["proc_hags"]           = new() { ["ru"] = "Аппаратное планирование GPU (HAGS)", ["en"] = "Hardware GPU Scheduling (HAGS)" },
            ["proc_hags_d"]         = new() { ["ru"] = "Переносит планирование очереди кадров с CPU на выделенный процессор видеокарты", ["en"] = "Offloads GPU frame scheduling from CPU to the GPU's dedicated scheduler" },
            ["proc_hags_w"]         = new() { ["ru"] = "Устанавливает HwSchMode=2 в HKLM\\...\\GraphicsDrivers.", ["en"] = "Sets HwSchMode=2 in HKLM\\...\\GraphicsDrivers." },
            ["proc_hags_y"]         = new() { ["ru"] = "Снижает нагрузку на CPU и задержку вывода; обязательно для генерации кадров (DLSS 3).", ["en"] = "Lowers CPU overhead and latency; required for Frame Generation (DLSS 3)." },
            ["proc_hags_s"]         = new() { ["ru"] = "Требуется перезагрузка ПК; на старых GPU GTX 10-й серии прирост минимален.", ["en"] = "Requires PC reboot; minimal benefit on older GTX 10-series GPUs." },

            ["proc_core_parking"]   = new() { ["ru"] = "Отключить парковку ядер CPU",        ["en"] = "Disable CPU Core Parking" },
            ["proc_core_parking_d"] = new() { ["ru"] = "Запрещает Windows усыплять ядра процессора (CPMINCORES = 100%)", ["en"] = "Prevents Windows from putting CPU cores to sleep (CPMINCORES = 100%)" },
            ["proc_core_parking_w"] = new() { ["ru"] = "Настраивает параметр CPMINCORES=100 для текущей схемы питания через powercfg.", ["en"] = "Sets CPMINCORES=100 on the active power plan via powercfg." },
            ["proc_core_parking_y"] = new() { ["ru"] = "Убирает микрофризы в играх при резком пробуждении спящих ядер CPU.", ["en"] = "Eliminates micro-stutters caused by waking up parked CPU cores." },
            ["proc_core_parking_s"] = new() { ["ru"] = "Слегка повышает температуру и энергопотребление CPU в простое.", ["en"] = "Slightly increases idle CPU temperature and power draw." },

            // ── Settings ──
            ["set_title"]           = new() { ["ru"] = "Настройки",                         ["en"] = "Settings" },
            ["set_subdesc"]         = new() { ["ru"] = "Параметры фоновой работы, резервное копирование и информация о приложении.", ["en"] = "Background behavior, system backup, and application info." },
            ["set_behavior"]        = new() { ["ru"] = "Поведение и безопасность",          ["en"] = "Behavior & Safety" },
            ["set_minimize_tray"]   = new() { ["ru"] = "Сворачивать в системный трей при закрытии", ["en"] = "Minimize to system tray on close" },
            ["set_minimize_tray_d"] = new() { ["ru"] = "Окно скроется в трей, а опрос телеметрии встанет на паузу (0% нагрузки)", ["en"] = "Hides window to tray and pauses telemetry polling (0% CPU load)" },
            ["set_about_title"]     = new() { ["ru"] = "О программе",                       ["en"] = "About" },
            ["set_about_desc"]      = new() { ["ru"] = "G4meB∞st v2.0 • Ультра-лёгкий оптимизатор Windows 10/11 для гейминга и повседневной жизни.", ["en"] = "G4meB∞st v2.0 • Ultra-lightweight Windows 10/11 optimizer for gaming and everyday life." },
            ["set_author"]          = new() { ["ru"] = "Автор: h4lfa",                       ["en"] = "Author: h4lfa" },
            ["set_github"]          = new() { ["ru"] = "Открыть GitHub",                    ["en"] = "Open GitHub" },

            // ── Automation & Process Killer (Stage 5.4) ──
            ["automation_title"]    = new() { ["ru"] = "Автоматизация и Process Killer",    ["en"] = "Automation & Process Killer" },
            ["automation_desc"]     = new() { ["ru"] = "Автозапуск Игрового режима по .exe игр и безопасное завершение фоновых процессов.", ["en"] = "Auto-start Gaming Mode on game .exe launch and safely close background hogs." },
            ["auto_games_title"]    = new() { ["ru"] = "Автозапуск по играм (.exe)",        ["en"] = "Game Auto-Detection (.exe)" },
            ["auto_games_enable"]   = new() { ["ru"] = "Автоматически включать Игровой режим при запуске игры из списка", ["en"] = "Auto-enable Gaming Mode when a tracked game launches" },
            ["auto_games_enable_d"] = new() { ["ru"] = "Лёгкая проверка процессов раз в 4 секунды; автооткат после закрытия игры", ["en"] = "Lightweight check every 4s; automatically reverts after game closes" },
            ["auto_add_game"]       = new() { ["ru"] = "+ Добавить игру (.exe)",            ["en"] = "+ Add Game (.exe)" },
            ["auto_remove"]         = new() { ["ru"] = "Удалить",                           ["en"] = "Remove" },
            ["auto_no_games"]       = new() { ["ru"] = "Список игр пуст. Нажмите «+ Добавить игру (.exe)», чтобы выбрать файл игры.", ["en"] = "No games added yet. Click '+ Add Game (.exe)' to select a game executable." },

            ["pk_title"]            = new() { ["ru"] = "Process Killer (Защита системных процессов)", ["en"] = "Process Killer (System Protected)" },
            ["pk_desc"]             = new() { ["ru"] = "Безопасное завершение лишних фоновых программ. Критические процессы Windows и античиты защищены от закрытия.", ["en"] = "Safely terminate heavy background apps. Critical Windows processes and anti-cheats are strictly protected." },
            ["pk_auto_kill"]        = new() { ["ru"] = "Закрывать отмеченные процессы при входе в Игровой режим", ["en"] = "Close checked processes when Gaming Mode activates" },
            ["pk_kill_now"]         = new() { ["ru"] = "Завершить отмеченные",              ["en"] = "Terminate Selected" },
            ["pk_killed_fmt"]       = new() { ["ru"] = "Завершено процессов: {0} ✓",        ["en"] = "Terminated processes: {0} ✓" },
            ["pk_add_custom"]       = new() { ["ru"] = "Добавить свой процесс",             ["en"] = "Add custom process" },
            ["pk_placeholder"]      = new() { ["ru"] = "например: steam.exe",                ["en"] = "e.g.: steam.exe" },
            ["pk_pick_running"]     = new() { ["ru"] = "Выбрать из запущенных",            ["en"] = "Pick from running" },
            ["pk_picker_title"]     = new() { ["ru"] = "Запущенные приложения",            ["en"] = "Running Applications" },
            ["pk_picker_desc"]      = new() { ["ru"] = "Отметьте процессы, которые нужно добавить в Process Killer (системные процессы и античиты скрыты).", ["en"] = "Select processes to add to Process Killer (critical Windows processes and anti-cheats are hidden)." },
            ["pk_picker_search"]    = new() { ["ru"] = "Поиск процесса...",                ["en"] = "Search process..." },
            ["pk_picker_add"]       = new() { ["ru"] = "Добавить выбранные",               ["en"] = "Add selected" },

            // ── Tray Menu ──
            ["tray_open"]           = new() { ["ru"] = "Открыть G4meB∞st",                  ["en"] = "Open G4meB∞st" },
            ["tray_toggle_boost"]   = new() { ["ru"] = "Вкл/Выкл Игровой режим",            ["en"] = "Toggle Gaming Mode" },
            ["tray_clean_ram"]      = new() { ["ru"] = "Очистить RAM",                      ["en"] = "Clean RAM" },
            ["tray_exit"]           = new() { ["ru"] = "Выход",                             ["en"] = "Exit" },
        };

        public static string Get(string key) =>
            S.TryGetValue(key, out var d) && d.TryGetValue(_lang, out var s) ? s : key;
    }
}
