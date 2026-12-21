async function loadOptions(url, filter, select, info, config = {}) {
    const {
        minLength = 2,
        limit = 20,
        emptyOptionText = '– brak –',
        tooShortText = `Wpisz co najmniej ${minLength} znaki.`,
        noResultsText = 'Brak wyników pasujących do filtra.'
    } = config;

    const name = filter.value.trim();
    if (name.length < minLength) {
        info.textContent = tooShortText;
        return;
    }

    const requestUrl = `${url}?name=${encodeURIComponent(name)}&limit=${limit}`;
    const response = await fetch(requestUrl, { headers: { 'Accept': 'application/json' } });
    if (response.status === 401) { info.textContent = 'Sesja wygasła – zaloguj się ponownie.'; return; }
    if (!response.ok) { info.textContent = 'Błąd serwera: HTTP ' + response.status; return; }

    const items = await response.json();

    if (select.multiple) {
        // Zachowaj wybrane opcje, żeby nie znikały przy kolejnym wyszukiwaniu
        const preserved = Array.from(select.selectedOptions);
        const preservedIds = new Set(preserved.map(o => o.value));

        select.replaceChildren(...preserved);
        for (const item of items) {
            if (!preservedIds.has(String(item.id))) {
                select.add(new Option(item.name, item.id));
            }
        }
    } else {
        select.replaceChildren(new Option(emptyOptionText, ''));
        for (const item of items) {
            select.add(new Option(item.name, item.id));
        }
    }

    info.textContent = items.length === 0
        ? noResultsText
        : `Znaleziono: ${items.length}. Wybierz z listy.`;
}

function wireLookup(selector, url, config) {
    document.querySelectorAll(selector).forEach(box => {
        const filter = box.querySelector('[data-lookup-filter]');
        const select = box.querySelector('select');
        const info = box.querySelector('[data-lookup-info]');
        const run = () => loadOptions(url, filter, select, info, config);

        box.querySelector('[data-lookup-button]').addEventListener('click', run);
        filter.addEventListener('keydown', e => {
            if (e.key === 'Enter') { e.preventDefault(); run(); }
        });

        let timer;
        filter.addEventListener('input', () => {
            clearTimeout(timer);
            timer = setTimeout(run, 300);
        });
    });
}

wireLookup('[data-publisher-lookup]', '/api/gravity/publishers', {
    emptyOptionText: '– brak wydawcy –',
    tooShortText: 'Wpisz co najmniej 2 znaki nazwy wydawcy.',
    noResultsText: 'Brak wydawców pasujących do filtra.'
});

wireLookup('[data-author-lookup]', '/api/gravity/authors', {
    tooShortText: 'Wpisz co najmniej 2 znaki nazwiska autora.',
    noResultsText: 'Brak autorów pasujących do filtra.'
});