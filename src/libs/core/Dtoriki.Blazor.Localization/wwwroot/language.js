/*
 * Меняет язык страницы по нажатию на элемент с атрибутом data-set-language.
 * Действующий язык содержит атрибут lang элемента html, выбор хранит cookie ASP.NET Core.
 */
(() => {
    const COOKIE_NAME = '.AspNetCore.Culture';
    const COOKIE_LIFETIME_SECONDS = 365 * 24 * 60 * 60;

    const root = document.documentElement;
    const subscribers = new Set();

    // Выбор, сделанный до подключения Blazor, передаётся при подписке.
    let selected = null;

    function save(language) {
        const value = encodeURIComponent(`c=${language}|uic=${language}`);
        const secure = location.protocol === 'https:' ? '; secure' : '';

        document.cookie = `${COOKIE_NAME}=${value}; path=/; max-age=${COOKIE_LIFETIME_SECONDS}; samesite=lax${secure}`;
    }

    function notify(subscriber) {
        return subscriber.invokeMethodAsync('OnLanguageChanged', selected);
    }

    async function select(language) {
        if (language === root.lang) {
            return;
        }

        selected = language;
        save(language);
        root.lang = language;

        // Без связи с сервером текст заменить нечем: страница открывается заново уже на новом языке.
        try {
            await Promise.all([...subscribers].map(notify));
        } catch {
            location.reload();
        }
    }

    document.addEventListener('click', event => {
        const button = event.target instanceof Element ? event.target.closest('[data-set-language]') : null;

        if (button) {
            select(button.dataset.setLanguage);
        }
    });

    window.pageLanguage = {
        subscribe(subscriber) {
            subscribers.add(subscriber);

            if (selected !== null) {
                notify(subscriber).catch(() => { });
            }

            return { dispose: () => { subscribers.delete(subscriber); } };
        },
    };
})();
