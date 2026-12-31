using System.Globalization;

namespace Visa2026.Module.Services;

/// <summary>Shared labels for Bulk Address and Travel lists, dialogs, and autocomplete.</summary>
public static class PersonBulkListUi
{
    public static string LoadingLabel() =>
        T("Loading…", "Yükleniyor…", "Ýüklenýär…", "Загрузка…");

    public static string Close() => T("Close", "Kapat", "Ýap", "Закрыть");
    public static string Cancel() => T("Cancel", "İptal", "Ýatyr", "Отмена");
    public static string Save() => T("Save", "Kaydet", "Ýatda sakla", "Сохранить");
    public static string SaveChanges() => T("Save changes", "Değişiklikleri kaydet", "Üýtgetmeleri ýatda sakla", "Сохранить изменения");
    public static string Delete() => T("Delete", "Sil", "Poz", "Удалить");
    public static string Edit() => T("Edit", "Düzenle", "Üýtget", "Изменить");

    public static string PersonalNumber(string? number) =>
        T("Personal number", "Kişisel numara", "Şahsy belgi", "Личный номер")
        + (string.IsNullOrWhiteSpace(number) ? string.Empty : " " + number.Trim());

    public static string Address1() => T("Address 1", "Adres 1", "Salgy 1", "Адрес 1");
    public static string SetAddress1() => T("Set Address 1", "Adres 1 gir", "Salgy 1 giriz", "Указать адрес 1");
    public static string ChangeAddress1() => T("Change Address 1", "Adres 1'i değiştir", "Salgy 1-i üýtget", "Изменить адрес 1");
    public static string AddressFilter() => T("Address 1 list filter", "Adres 1 liste süzgeci", "Salgy 1 sanaw süzgüji", "Фильтр списка адреса 1");
    public static string AddressPlaceholder() =>
        T("Start typing a street, district or city",
            "Sokak, mahalle veya şehir yazın",
            "Köçe, etrap ýa-da şäher ýazyň",
            "Начните вводить улицу, район или город");
    public static string AddressEmptyHint() =>
        T("Start typing to search saved addresses. Use the + button to add a new one.",
            "Kayıtlı adresleri aramak için yazın. Yeni eklemek için + düğmesini kullanın.",
            "Saklanan salgylary gözlemek üçin ýazyň. Täzesini goşmak üçin + düwmesine basyň.",
            "Начните вводить, чтобы найти сохранённые адреса. Нажмите +, чтобы добавить новый.");
    public static string AddressNoun() => T("address", "adres", "salgy", "адрес");
    public static string AddressNounPlural() => T("addresses", "adresler", "salgylar", "адреса");
    public static string CannotChangeAddress() =>
        T("Your role cannot change Address 1.",
            "Rolünüz Adres 1'i değiştiremez.",
            "Siziň roluňyz Salgy 1-i üýtgedip bilmeýär.",
            "Ваша роль не позволяет изменить адрес 1.");
    public static string PersonGone() =>
        T("This person is no longer on the list.",
            "Bu kişi artık listede yok.",
            "Bu adam indi sanawda ýok.",
            "Этого человека больше нет в списке.");
    public static string NoProfileForAddress() =>
        T("No application profile is available to save this address.",
            "Bu adresi kaydetmek için başvuru profili yok.",
            "Bu salgyny ýatda saklamak üçin arza profili ýok.",
            "Нет профиля заявки, чтобы сохранить этот адрес.");
    public static string ExcelDownloadUnavailable() =>
        T("Excel download is not available.",
            "Excel indirme kullanılamıyor.",
            "Excel ýüklemek elýeterli däl.",
            "Скачивание Excel недоступно.");

    public static string RecordTravel() => T("Record travel", "Seyahat kaydet", "Syýahat ýaz", "Записать поездку");
    public static string EditTravel() => T("Edit travel", "Seyahati düzenle", "Syýahaty üýtget", "Изменить поездку");
    public static string DeleteTravel() => T("Delete travel", "Seyahati sil", "Syýahaty poz", "Удалить поездку");
    public static string TravelDate() => T("Travel date", "Seyahat tarihi", "Syýahat senesi", "Дата поездки");
    public static string EntryOrLeave() => T("Entry or leave", "Giriş veya çıkış", "Giriş ýa-da çykyş", "Въезд или выезд");
    public static string Customs() => T("Customs", "Gümrük", "Gümrük", "Таможня");
    public static string Reason() => T("Reason", "Neden", "Sebäp", "Причина");
    public static string TravelFilter() => T("Travel list filter", "Seyahat liste süzgeci", "Syýahat sanaw süzgüji", "Фильтр списка поездок");
    public static string HistoryEmpty() =>
        T("No country leave or arrival recorded yet.",
            "Henüz ülkeden çıkış veya giriş kaydı yok.",
            "Ýurtdan çykyş ýa-da giriş heniz ýazylmady.",
            "Выезд или въезд ещё не записан.");
    public static string CustomsNoun() => T("customs post", "gümrük kapısı", "gümrük nokady", "таможенный пункт");
    public static string CustomsNounPlural() => T("customs posts", "gümrük kapıları", "gümrük nokatlary", "таможенные пункты");
    public static string ReasonNoun() => T("reason", "neden", "sebäp", "причина");
    public static string ReasonNounPlural() => T("reasons", "nedenler", "sebepler", "причины");
    public static string CustomsPlaceholder() =>
        T("Start typing a customs post",
            "Gümrük kapısı yazın",
            "Gümrük nokadyny ýazyň",
            "Начните вводить таможенный пункт");
    public static string CustomsEmptyHint() =>
        T("Start typing to search customs posts. Use the + button to add a new one.",
            "Gümrük kapılarını aramak için yazın. Yeni eklemek için + düğmesini kullanın.",
            "Gümrük nokatlaryny gözlemek üçin ýazyň. Täzesini goşmak üçin + düwmesine basyň.",
            "Начните вводить, чтобы найти таможенные пункты. Нажмите +, чтобы добавить новый.");
    public static string ReasonPlaceholder() =>
        T("Start typing a reason", "Neden yazın", "Sebäp ýazyň", "Начните вводить причину");
    public static string ReasonEmptyHint() =>
        T("Start typing to search saved reasons. Use the + button to add a new one.",
            "Kayıtlı nedenleri aramak için yazın. Yeni eklemek için + düğmesini kullanın.",
            "Saklanan sebepleri gözlemek üçin ýazyň. Täzesini goşmak üçin + düwmesine basyň.",
            "Начните вводить, чтобы найти сохранённые причины. Нажмите +, чтобы добавить новый.");
    public static string CannotRecordTravel() =>
        T("Your role cannot record travel.",
            "Rolünüz seyahat kaydedemez.",
            "Siziň roluňyz syýahat ýazyp bilmeýär.",
            "Ваша роль не позволяет записывать поездки.");
    public static string CannotDeleteTravel() =>
        T("Your role cannot delete travel.",
            "Rolünüz seyahat silemez.",
            "Siziň roluňyz syýahaty pozup bilmeýär.",
            "Ваша роль не позволяет удалять поездки.");
    public static string TravelGone() =>
        T("This travel record is no longer on the list.",
            "Bu seyahat kaydı artık listede yok.",
            "Bu syýahat ýazgysy indi sanawda ýok.",
            "Этой записи о поездке больше нет в списке.");
    public static string EnterCustoms() =>
        T("Enter a customs post.", "Gümrük kapısı girin.", "Gümrük nokadyny giriziň.", "Введите таможенный пункт.");
    public static string CustomsGone() =>
        T("This customs post is no longer in the list.",
            "Bu gümrük kapısı artık listede yok.",
            "Bu gümrük nokady indi sanawda ýok.",
            "Этого таможенного пункта больше нет в списке.");
    public static string NoProfileForReason() =>
        T("No application profile is available to save this reason.",
            "Bu nedeni kaydetmek için başvuru profili yok.",
            "Bu sebäbi ýatda saklamak üçin arza profili ýok.",
            "Нет профиля заявки, чтобы сохранить эту причину.");
    public static string EnterTravelDate() =>
        T("Enter the travel date.", "Seyahat tarihini girin.", "Syýahat senesini giriziň.", "Введите дату поездки.");
    public static string ChooseEntryOrLeave() =>
        T("Choose Entry or Leave.", "Giriş veya Çıkış seçin.", "Giriş ýa-da Çykyş saýlaň.", "Выберите въезд или выезд.");
    public static string ChooseCustoms() =>
        T("Choose the customs post.", "Gümrük kapısını seçin.", "Gümrük nokadyny saýlaň.", "Выберите таможенный пункт.");
    public static string ReasonTooLong() =>
        T("Reason is too long.", "Neden çok uzun.", "Sebäp gaty uzyn.", "Причина слишком длинная.");

    public static string ClickOrTypeToSearch() =>
        T("Click or type to search", "Aramak için tıklayın veya yazın", "Gözlemek üçin basyň ýa-da ýazyň", "Нажмите или начните вводить");
    public static string AddNew() => T("Add new", "Yeni ekle", "Täze goş", "Добавить");
    public static string AddNewField(string field) =>
        T("Add new " + field, "Yeni " + field + " ekle", "Täze " + field + " goş", "Добавить " + field);
    public static string NewItem() => T("New", "Yeni", "Täze", "Новый");
    public static string UsedCount(int count) =>
        T("Used " + count + "×", count + "× kullanıldı", count + "× ulanyldy", "Использовано " + count + "×");
    public static string EditField(string field, string text) =>
        T("Edit " + field + ": " + text, field + " düzenle: " + text, field + " üýtget: " + text, "Изменить " + field + ": " + text);
    public static string ClearField(string field) =>
        T("Clear " + field, field + " temizle", field + " arassala", "Очистить " + field);
    public static string Unavailable(string items) =>
        T(items + " unavailable", items + " kullanılamıyor", items + " elýeterli däl", items + " недоступны");
    public static string SavedClickEdit(string noun) =>
        T("Saved " + noun + ". Click it to edit, or × to choose another.",
            "Kayıtlı " + noun + ". Düzenlemek için tıklayın veya başka seçmek için ×.",
            "Saklanan " + noun + ". Üýtgetmek üçin basyň, ýa-da başgasyny saýlamak üçin ×.",
            "Сохранённый " + noun + ". Нажмите, чтобы изменить, или ×, чтобы выбрать другой.");
    public static string SavedChooseAnother(string noun) =>
        T("Saved " + noun + ". × to choose another.",
            "Kayıtlı " + noun + ". Başka seçmek için ×.",
            "Saklanan " + noun + ". Başgasyny saýlamak üçin ×.",
            "Сохранённый " + noun + ". ×, чтобы выбрать другой.");
    public static string PickSaved(string noun) =>
        T("Pick a saved " + noun + ", or type to narrow the list.",
            "Kayıtlı bir " + noun + " seçin veya listeyi daraltmak için yazın.",
            "Saklanan " + noun + " saýlaň, ýa-da sanawy daraltmak üçin ýazyň.",
            "Выберите сохранённый " + noun + " или начните вводить, чтобы сузить список.");
    public static string SavedPressEnter(string noun) =>
        T("Saved " + noun + ". Press Enter to select it.",
            "Kayıtlı " + noun + ". Seçmek için Enter'a basın.",
            "Saklanan " + noun + ". Saýlamak üçin Enter basyň.",
            "Сохранённый " + noun + ". Нажмите Enter, чтобы выбрать.");
    public static string MatchCount(int total, string noun, string plural) =>
        T(total + " saved " + (total == 1 ? noun : plural) + " match. Pick one from the list.",
            total + " kayıtlı " + (total == 1 ? noun : plural) + " eşleşti. Listeden birini seçin.",
            total + " saklanan " + (total == 1 ? noun : plural) + " gabat geldi. Sanawdan birini saýlaň.",
            total + " сохранённых " + (total == 1 ? noun : plural) + ". Выберите один из списка.");
    public static string NoMatchAdd(string noun, string query) =>
        T("No saved " + noun + " matches “" + query + "”. Use the + button to add it as a new " + noun + ".",
            "“" + query + "” ile eşleşen kayıtlı " + noun + " yok. Yeni " + noun + " olarak eklemek için + düğmesini kullanın.",
            "“" + query + "” bilen gabat gelýän saklanan " + noun + " ýok. Täze " + noun + " hökmünde goşmak üçin + düwmesine basyň.",
            "Нет сохранённого " + noun + ", совпадающего с «" + query + "». Нажмите +, чтобы добавить новый " + noun + ".");
    public static string NoMatch(string noun, string query) =>
        T("No saved " + noun + " matches “" + query + "”.",
            "“" + query + "” ile eşleşen kayıtlı " + noun + " yok.",
            "“" + query + "” bilen gabat gelýän saklanan " + noun + " ýok.",
            "Нет сохранённого " + noun + ", совпадающего с «" + query + "».");
    public static string ItemSelected(string title) =>
        T(title + " selected.", title + " seçildi.", title + " saýlandy.", title + " выбран.");
    public static string AddedAndSelected(string noun) =>
        T("New " + noun + " added and selected.",
            "Yeni " + noun + " eklendi ve seçildi.",
            "Täze " + noun + " goşuldy we saýlandy.",
            "Новый " + noun + " добавлен и выбран.");

    public static string AddField(string field) =>
        T("Add " + field, field + " ekle", field + " goş", "Добавить " + field);
    public static string EditNamedField(string field) =>
        T("Edit " + field, field + " düzenle", field + " üýtget", "Изменить " + field);
    public static string AddAddress() => T("Add address", "Adres ekle", "Salgy goş", "Добавить адрес");
    public static string AddCustomsPost() => T("Add customs post", "Gümrük kapısı ekle", "Gümrük nokady goş", "Добавить таможенный пункт");
    public static string AddReason() => T("Add reason", "Neden ekle", "Sebäp goş", "Добавить причину");
    public static string AddLocation() => T("Add location", "Konum ekle", "Ýer goş", "Добавить место");
    public static string AddPurpose() => T("Add purpose", "Amaç ekle", "Maksat goş", "Добавить цель");
    public static string EnterAddress() => T("Enter an address.", "Adres girin.", "Salgy giriziň.", "Введите адрес.");
    public static string EnterReason() => T("Enter a reason.", "Neden girin.", "Sebäp giriziň.", "Введите причину.");
    public static string EnterPurpose() => T("Enter a purpose.", "Amaç girin.", "Maksat giriziň.", "Введите цель.");
    public static string EnterContractorMinistry() => T("Enter a contractor ministry.", "Yüklenici bakanlığını girin.", "Potratçy ministrligini giriziň.", "Введите министерство подрядчика.");
    public static string AddContractorMinistry() => T("Add contractor ministry", "Yüklenici bakanlığı ekle", "Potratçy ministrligini goş", "Добавить министерство подрядчика");
    public static string ContractorMinistry() => T("Contractor Ministry", "Yüklenici bakanlığı", "Potratçy ministrligi", "Министерство подрядчика");
    public static string EnterLocation() => T("Enter a location.", "Konum girin.", "Ýer giriziň.", "Введите место.");
    public static string LocationName() => T("Location name", "Konum adı", "Ýeriň ady", "Название места");
    public static string Purpose() => T("Purpose", "Amaç", "Maksat", "Цель");
    public static string Address() => T("Address", "Adres", "Salgy", "Адрес");
    public static string UseAtMost(int maxLength) =>
        T("Use at most " + maxLength + " characters.",
            "En fazla " + maxLength + " karakter kullanın.",
            "Iň köp " + maxLength + " nyşan ulanyň.",
            "Используйте не более " + maxLength + " символов.");
    public static string AlreadyExists(string display) =>
        T("“" + display + "” already exists in this list. Close this dialog and search for it.",
            "“" + display + "” bu listede zaten var. Bu pencereyi kapatıp arayın.",
            "“" + display + "” bu sanawda eýýäm bar. Bu penjiräni ýapyň we ony gözläň.",
            "«" + display + "» уже есть в этом списке. Закройте это окно и найдите его.");
    public static string AddressAlreadyExists() =>
        T("This address already exists in the list. Close this dialog and search for it.",
            "Bu adres listede zaten var. Bu pencereyi kapatıp arayın.",
            "Bu salgy sanawda eýýäm bar. Bu penjiräni ýapyň we ony gözläň.",
            "Этот адрес уже есть в списке. Закройте это окно и найдите его.");
    public static string EditSavedHint(int useCount, string noun, bool location)
    {
        var used = useCount <= 0 ? 0 : useCount;
        var rename = T(
            "Used " + used + "×. Renaming changes this " + noun + " wherever it is selected.",
            used + "× kullanıldı. Yeniden adlandırmak, seçildiği her yerde bu " + noun + " değerini değiştirir.",
            used + "× ulanyldy. Adyny üýtgetmek, saýlanan her ýerde bu " + noun + " gymmatyny üýtgedýär.",
            "Использовано " + used + "×. Переименование меняет этот " + noun + " везде, где он выбран.");
        if (location)
            return rename;
        return rename + " " + LineBreaksBecomeSpaces();
    }
    public static string AddSavedHint(bool location) =>
        location
            ? T("It is saved to the list right away and added to this field.",
                "Hemen listeye kaydedilir ve bu alana eklenir.",
                "Derrew sanawa ýazylýar we bu meýdana goşulýar.",
                "Сразу сохраняется в списке и добавляется в это поле.")
            : T("It is saved to the list right away and selected in this field. Line breaks become spaces.",
                "Hemen listeye kaydedilir ve bu alanda seçilir. Satır sonları boşluk olur.",
                "Derrew sanawa ýazylýar we bu meýdanda saýlanýar. Setir aralyklary boşluk bolýar.",
                "Сразу сохраняется в списке и выбирается в этом поле. Переводы строк становятся пробелами.");
    public static string LineBreaksBecomeSpaces() =>
        T("Line breaks become spaces.", "Satır sonları boşluk olur.", "Setir aralyklary boşluk bolýar.", "Переводы строк становятся пробелами.");

    public static string T(string en, string tr, string tk, string ru)
    {
        var name = CultureInfo.CurrentUICulture.Name ?? string.Empty;
        if (name.StartsWith("tr", StringComparison.OrdinalIgnoreCase))
            return tr;
        if (name.StartsWith("tk", StringComparison.OrdinalIgnoreCase))
            return tk;
        if (name.StartsWith("ru", StringComparison.OrdinalIgnoreCase))
            return ru;
        return en;
    }
}