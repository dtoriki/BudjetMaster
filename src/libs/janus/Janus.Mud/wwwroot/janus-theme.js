/*
 * Подключается обычным скриптом в head, чтобы тема применилась до первой отрисовки.
 * Атрибут data-janus-theme элемента html содержит действующую тему, data-janus-theme-mode — выбор пользователя.
 */
(() => {
    const STORAGE_KEY = 'janus-theme';
    const MODES = ['system', 'light', 'dark'];

    const root = document.documentElement;
    const systemDark = window.matchMedia('(prefers-color-scheme: dark)');
    const subscribers = new Set();

    let mode = normalize(readMode());

    function normalize(value) {
        return MODES.includes(value) ? value : 'system';
    }

    // Хранилище недоступно, если браузер запрещает данные сайтов: выбор действует до закрытия страницы.
    function readMode() {
        try {
            return localStorage.getItem(STORAGE_KEY);
        } catch {
            return null;
        }
    }

    function saveMode() {
        try {
            localStorage.setItem(STORAGE_KEY, mode);
        } catch {
        }
    }

    function isDark() {
        return mode === 'dark' || (mode === 'system' && systemDark.matches);
    }

    function notify(subscriber) {
        return subscriber.invokeMethodAsync('OnThemeChanged', mode, isDark()).catch(() => { });
    }

    function apply() {
        root.dataset.janusTheme = isDark() ? 'dark' : 'light';
        root.dataset.janusThemeMode = mode;
        subscribers.forEach(notify);
    }

    systemDark.addEventListener('change', apply);

    window.addEventListener('storage', event => {
        if (event.key === STORAGE_KEY || event.key === null) {
            mode = normalize(readMode());
            apply();
        }
    });

    window.janusTheme = {
        setMode(value) {
            mode = normalize(value);
            saveMode();
            apply();
        },
        subscribe(subscriber) {
            subscribers.add(subscriber);
            notify(subscriber);

            return { dispose: () => { subscribers.delete(subscriber); } };
        },
    };

    apply();
})();
