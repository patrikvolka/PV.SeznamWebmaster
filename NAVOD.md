# Seznam Webmaster – příručka pro administrátora

[English](GUIDE.md) · **Čeština**

Modul **Seznam Webmaster** propojuje web s vyhledávačem Seznam.cz. Umí tři věci:

- **ověřit vlastnictví webu** v nástroji Seznam Webmaster (vloží do stránek ověřovací kód),
- **zobrazit statistiky indexace**: kolik stránek Seznam objevil, uložil, zařadil do výsledků hledání a kolik má chyb,
- **poslat nové a změněné stránky k rychlé indexaci** přes službu IndexNow, takže se ve výsledcích hledání objeví dřív.

Technické podrobnosti pro vývojáře jsou v [README.cs.md](README.cs.md).

---

## 1. Než začnete

Budete potřebovat:

- přístup do administrace webu s rolí **Administrator** (nebo s oprávněním popsaným v kapitole 6),
- účet Seznam.cz a web přidaný v [Seznam Webmaster](https://reporter.seznam.cz/wm/),
- zapnuté moduly **Seznam Webmaster** a **Sitemaps** v **Konfigurace → Funkce** (Features).

## 2. Ověření webu u Seznamu

1. V Seznam Webmaster přidejte web a jako způsob ověření zvolte **meta tag**.
2. Zkopírujte z něj jen hodnotu atributu `content` (dlouhý kód).
3. V administraci otevřete **Nastavení → Seznam Webmaster**.
4. Kód vložte do pole **Ověřovací kód (meta tag)** a klikněte na **Uložit**.
5. V Seznam Webmaster dokončete ověření.

Kód se vkládá do všech stránek webu, administrace ho neobsahuje.

## 3. Nastavení modulu

Otevřete **Nastavení → Seznam Webmaster**.

| Pole | Co zadat |
| --- | --- |
| **Ověřovací kód (meta tag)** | Kód z Seznam Webmaster (kapitola 2). |
| **API klíč Seznam Reporter** | Klíč z Seznam Webmaster, sekce **API**. Bez něj se nezobrazí statistiky. Po uložení se už nezobrazuje a ukládá se zašifrovaný. Když pole necháte prázdné, uložený klíč zůstane. Po přesunu webu na jiný server je potřeba klíč zadat znovu. |
| **Smazat uložený API klíč** | Zobrazí se jen při uloženém klíči. Zaškrtněte a uložte, pokud chcete klíč odebrat. |
| **Klíč IndexNow** | Klikněte na **Vygenerovat** a pak na **Uložit**. Tlačítko vyplní náhodný klíč o 32 znacích. Můžete zadat i vlastní řetězec o délce 8 až 128 znaků z písmen bez diakritiky, číslic a pomlček. Nikde ho nemusíte registrovat. Vyplněný klíč zbytečně neměňte: tlačítko se proto před přepsáním zeptá, protože Seznam pak starý klíč odmítne. |
| **Automaticky odesílat adresy k indexaci** | Zapnuté: při publikování, zrušení publikace nebo smazání stránky s vlastní adresou se adresa sama odešle Seznamu. |

Po uložení je klíč IndexNow vidět na adrese `https://váš-web/KLÍČ.txt`. Seznam si ho tam ověří při každém odeslání.

## 4. Běžné úlohy

### Prohlížení statistik

Otevřete **Nástroje → Analytika → Seznam Webmaster → Přehled**.

- **Aktuální stav webu**: počet stránek objevených robotem, uložených v databázi robota, v indexu (ve výsledcích
  hledání), s přesměrováním a s chybou.
- **Vývoj webu v čase**: graf týchž hodnot po dnech. Najetím myši na graf zobrazíte hodnoty pro konkrétní den.
- **Stránky s chybou**: na konci přehledu, adresy, které Seznam hlásí jako chybné. Zobrazí se, jen když nějaké jsou. Kliknutím
  stránku otevřete.

Pokud se nahoře zobrazí modré upozornění „API klíč je platný, Seznam pro web zatím nemá data“, je nastavení
v pořádku, jen Seznam pro web ještě nic nenasbíral. U nově ověřených webů to trvá i několik dní.

Statistiky se ze Seznamu načítají nejvýš jednou za hodinu, mezitím přehled ukazuje uložená data. Pod upozorněními
je vidět, kdy byla data načtena. Odkazem **Obnovit** je načtete ze Seznamu hned.

Když Seznam statistiky nevydá, zobrazí se nahoře červené upozornění s důvodem, například „Seznam odmítl API klíč
(HTTP 401)“ a pod ním odpověď Seznamu (např. *API key does not exist.*). Postup je v kapitole 7.

### Odeslání jedné stránky k indexaci

Na **Přehledu** v rámečku **IndexNow – odeslat adresu** zadejte úplnou adresu stránky (začínající `https://`) a
klikněte na **Odeslat**. Odeslat lze jen stránky vašeho webu, adresy jiných webů Seznam nepřijme.

### Odeslání celého webu k indexaci

Na **Přehledu** v rámečku **IndexNow – odeslat sitemapy** klikněte na **Odeslat všechny sitemapy**. Odešlou se adresy
ze všech zapnutých sitemap z **Konfigurace → SEO → Sitemapy**. Hodí se po spuštění webu nebo po velké úpravě obsahu.
Nepoužívejte to často, stačí jednou po větší změně.

### Automatické odesílání

Když je v nastavení zapnuté **Automaticky odesílat adresy k indexaci**, nemusíte nic dělat. Seznam se sám dozví, když:

- publikujete stránku, článek nebo jiný obsah s vlastní adresou (po změně adresy i o původní adrese),
- zrušíte publikování obsahu,
- obsah smažete.

U zrušeného a smazaného obsahu Seznam stránku znovu navštíví, zjistí, že už neexistuje, a vyřadí ji z výsledků
hledání. Widgety, menu a obsah bez adresy se neodesílají. Když publikujete více položek najednou (např. import),
odešlou se všechny adresy jedním hromadným požadavkem.

Pro plánované publikování (publikovat později) vyplňte **Základní URL** v **Nastavení → Obecné**. Bez ní web při
plánované publikaci nezná svou adresu a stránku Seznamu neohlásí.

## 5. Licence

Modul je open source pod licencí [MIT](LICENSE) a nevyžaduje žádný licenční klíč. Všechny funkce jsou k dispozici hned po zapnutí.

## 6. Oprávnění

Vše v modulu chrání oprávnění **Spravovat Seznam Webmaster**. Role Administrator ho má automaticky. Jiné roli ho
přidáte v **Řízení přístupu → Role → (role) → Upravit**, v části modulu Seznam Webmaster.

## 7. Řešení problémů

| Problém | Co zkontrolovat |
| --- | --- |
| Seznam web neověří | Je kód uložený v nastavení? Ve zdrojovém kódu úvodní stránky webu (Ctrl+U) hledejte `seznam-wmt`. Vkládá se jen hodnota `content`, ne celý tag. |
| „Není vyplněný API klíč Seznam Reporter“ | Vyplňte API klíč v nastavení. |
| „Seznam odmítl API klíč (HTTP 401)“ | Klíč je neplatný nebo zrušený (odpověď *API key does not exist.*). Zkopírujte klíč znovu ze Seznam Webmaster (sekce **API**), vložte ho do **API klíč Seznam Reporter** a uložte. Totéž po přesunu webu na jiný server nebo po obnově zálohy: uložený klíč je zašifrovaný a na novém serveru nejde přečíst. |
| „Seznam Reporter API vrátilo chybu“ nebo „… není dostupné“ | Problém na straně Seznamu nebo připojení serveru. Zkuste to později. |
| „API klíč je platný, Seznam pro web zatím nemá data“ | Nic nenastavujte, počkejte několik dní. Zkontrolujte jen, že je web v Seznam Webmaster ověřený (kapitola 2). |
| Statistiky jsou starší, než čekáte | Přehled drží data ze Seznamu až hodinu. Klikněte na **Obnovit**. |
| „Adresa nepatří k tomuto webu“ | Odesílat lze jen adresy vlastního webu (stejná doména, u webu s cestou v adrese i stejná cesta). Pokud hláška ukazuje jinou adresu webu, než jakou používáte, opravte **Základní URL** v **Nastavení → Obecné**. |
| „Odeslání adresy selhalo: …“ nebo „Zpracování sitemap selhalo: …“ | Za dvojtečkou je důvod, řiďte se jím. Nejčastější jsou v dalších řádcích. |
| „… není vyplněný klíč IndexNow“ | Vyplňte **Klíč IndexNow** v **Nastavení → Seznam Webmaster**. |
| „Seznam neověřil klíč IndexNow (HTTP 403)“ | Otevřete adresu z hlášky v prohlížeči. Musí zobrazit klíč. Pokud ukazuje jiný web, než používáte, opravte **Základní URL** v **Nastavení → Obecné**. |
| „Seznam odmítl adresy… (HTTP 422)“ | Adresy patří jinému webu, než pro který platí klíč. Zkontrolujte **Základní URL**. |
| „Seznam dostává příliš mnoho požadavků (HTTP 429)“ | Počkejte a zkuste to později. Celý web neodesílejte opakovaně. |
| „Seznam není dostupný“ | Výpadek Seznamu nebo připojení serveru. Zkuste to později. |
| „Sitemapu se nepodařilo stáhnout nebo přečíst“ | Otevře se sitemapa v prohlížeči? Pokud web běží za proxy, vyplňte **Základní URL** v **Nastavení → Obecné**. |
| Část adres odešla, část sitemap selhala | Hláška uvádí počet odeslaných adres, počet neúspěšných sitemap a důvod. Po odstranění důvodu odešlete sitemapy znovu. |
| „Sitemapy neobsahují žádné adresy tohoto webu“ | Sitemapy jsou prázdné, nebo obsahují adresy jiné domény. Zkontrolujte je v **Konfigurace → SEO → Sitemapy** a **Základní URL**. |
| Tlačítka pro odeslání nejdou stisknout | Chybí klíč IndexNow, nebo (u sitemap) nejsou žádné zapnuté sitemapy. |
