# Mijia Tray 2.0.7 · Xiaomi Mijia Monitor Light Bar 1S (MJGJD02YL)

**Сломался пульт Xiaomi Mijia Monitor Light Bar 1S — что делать?** Если шайба не реагирует, проверьте батарейки и привязку. Если пульт сломан, потерялся или оказался от другой модели, Mijia Tray позволяет управлять лампой из Windows. На совместимой прошивке можно обойтись без Mi Home и китайского аккаунта.

**[Скачать для Windows x64](https://github.com/zetzet44552178-afk/MijiaTray/releases/latest/download/MijiaTray-win-x64.zip)** · [Проверить пульт](https://zetzet44552178-afk.github.io/MijiaTray/#check) · [Подключить лампу](#setup) · [Нет связи](#help)

**Xiaomi Mijia Monitor Light Bar 1S remote not working?** [Here’s what to do if the dial stops responding](https://zetzet44552178-afk.github.io/MijiaTray/en.html). Control power, brightness and color temperature from Windows using the tray icon or hotkeys. The tray UI supports Russian and English. [English setup guide](#english) · [Download ZIP](https://github.com/zetzet44552178-afk/MijiaTray/releases/latest/download/MijiaTray-win-x64.zip)

<p>
  <img src="dark.png" width="46%" alt="Mijia Tray в тёмной теме — яркость, температура и пять профилей">
  <img src="light.png" width="46%" alt="Светлая тема панели управления лампой Xiaomi 1S">
</p>

**Обновление с предыдущей версии.** Выйдите из приложения, сохраните копию папки и распакуйте ZIP поверх неё. Не удаляйте MijiaTray.json и файлы привязки. Сборка без цифровой подписи. Для дополнительных функций Bridge нужен ASP.NET Core Runtime 11 x64.

## Что изменилось в 2.0.7

При запуске лампа иногда отвечает на поиск раньше, чем готова принимать команды. После тайм-аута miIO программа снова проверяет Yeelight LAN. Если роутер сменил IP, а Windows помнит два адреса лампы, программа проверяет второй адрес и сверяет идентификатор устройства. При смене привязки приложение прекращает использовать прежний резервный канал.

При потере связи **Caps + D** запускает поиск лампы. Программа ждёт до 45 секунд и сверяет питание перед переключением. Если лампа сама начала мигать, включённая по умолчанию [защита от мигания](GUIDE.md) проверит эффект и попытается его остановить. Для этого нужны работающий ПК и доступ по Yeelight LAN.

**Ограничение miIO.** На проверенной MJGJD02YL с прошивкой 20 управление по Yeelight LAN работает. После подключения к роутеру лампа отвечала на обнаружение miIO, но не на запросы с сохранённым токеном. Если после отключения питания лампа закроет TCP 55443, автоматическое восстановление не гарантировано. [Проверка резерва и мастер восстановления](GUIDE.md)

## Почему я сделал Mijia Tray

У меня пульт не работал с первого дня. Лампа оказалась **1S (MJGJD02YL)**, а в комплекте было колёсико от первого поколения **MJGJD01YL**. С моей лампой оно так и не заработало. Mi Home попросил китайский номер телефона. А я просто хотел вечером включить свет одной рукой, не сворачивая игру.

Поэтому я сделал себе пульт для Windows. Теперь я включаю свет с клавиатуры, кручу колёсико мыши над значком в трее и выбираю профиль под игру или чтение. Выкладываю проект для тех, кто оказался в похожей ситуации.

> Проверено на одной **Xiaomi Mijia Monitor Light Bar 1S**, модель **MJGJD02YL**, идентификатор `yeelink.light.lamp22`, прошивка `2.1.7_0020`. Панель доступна на русском и английском языках. Поддержка других моделей и прошивок не проверена. Приложение заменяет функции пульта на ПК. Оно не чинит физическое колёсико и не связывает пульт первого поколения с 1S.

## Если лампа не реагирует на пульт

1. Сверьте маркировку **MJGJD02YL** на лампе. Проверьте питание и две батарейки AAA в пульте.
2. Если у вас сменная шайба той же модели 1S, подайте питание на лампу и вставьте батарейки. В течение первой минуты удерживайте колёсико три секунды. При успешной привязке свет пульсирует. [Инструкция для 1S](https://manuals.plus/m/4995f008ac2dedaea8af57518c7cce021b828bb046ea8b39d5565ed1280c1887).
3. Если шайба сломана или её нет, попробуйте управление с ПК. Для первой привязки нужна доступная сеть настройки лампы. Не сбрасывайте рабочее подключение ради проверки.

<a id="setup"></a>
## Как включить лампу без пульта

Понадобятся Windows x64 с .NET Framework 4.8, Wi-Fi на ПК для первичной настройки и питание лампы. Я использую Windows 11. Устанавливать драйверы, вскрывать лампу и менять прошивку не требуется.

### Сначала проверьте прямое подключение

1. Распакуйте **MijiaTray-win-x64.zip** в отдельную папку, куда у вас есть право записи. Программы в архиве не подписаны. Если предпочитаете собрать их самостоятельно, см. [сборку](#build).
2. Когда лампа находится в режиме настройки, подключите Wi-Fi компьютера к её сети `yeelink-light-lamp22_…`. Сообщение Windows «Без подключения к Интернету» в этой сети ожидаемо. Проверьте, что выбрали именно свою лампу.
3. Запустите **MijiaTray.exe**. Нажмите значок лампы у часов, при необходимости откройте скрытые значки. Дождитесь статуса «В сети». Попробуйте **Caps + D**.
4. Если всё работает, решите, нужен ли вам роутер. На моей лампе временная точка Wi-Fi со временем отключалась. Для повседневной работы я использую **Yeelight LAN**.

Если ваша лампа уже подключена к роутеру и управляется другим способом, сохраните рабочую настройку. Для первой привязки этой версии нужна доступная точка лампы. Одного IP-адреса на новом ПК недостаточно.

### Как подключить к домашнему роутеру без Mi Home

**Режим зависит от прошивки.** Для него нужны один активный домашний Ethernet-интерфейс с IPv4, шлюзом и маской `255.255.255.0`, а также Wi-Fi роутера 2,4 ГГц с WPA2. Лампа и ПК должны быть в одной подсети с доступом друг к другу. Подсеть `10.10.1.x` зарезервирована для настройки, адрес лампы на роутере не должен оканчиваться на `.1`.

> **Перед отправкой пароля.** Точка настройки лампы открыта. Используйте отдельную доверенную сеть для устройств с уникальным паролем и доступом с вашего ПК. Yeelight LAN позволяет любому, кто может подключиться к порту лампы, управлять светом без пароля. Не открывайте этот порт в интернет. После перехода на роутер токен miIO может измениться, а возврат к точке лампы может потребовать заводского сброса с потерей привязок.

1. Оставьте Ethernet подключённым к роутеру, а Wi-Fi ПК — к точке лампы. Правой кнопкой по значку Mijia Tray → **Выход**.
2. Запустите **RouterSetup.exe** из той же папки. Введите имя и пароль **сети роутера**. Мастер принимает SSID до 32 байт и пароль WPA2 из 8–63 печатных символов ASCII.
3. Если принимаете риски, отметьте согласие и подтвердите одну попытку. Мастер проверит модель и запомнит устройство. Он попробует включить Yeelight LAN, если порт закрыт. Данные сети отправляются только после успешного чтения состояния через TCP 55443.
4. После подключения мастер ищет лампу на роутере. Если поиск не дал результата, введите IP лампы из списка клиентов роутера и нажмите **Проверить IP**. Дождитесь подтверждения Yeelight LAN.
5. Закройте мастер и снова запустите **MijiaTray.exe**. Проверьте значок и яркость. Wi-Fi компьютера для повседневной работы через Ethernet больше не нужен.

**При обновлении** выйдите из программы и замените только файлы из архива. Сохраните местные настройки и файлы привязки в прежней папке под той же учётной записью Windows.

## Mijia Tray 2.0

Вкладка **Поле** управляет двумя параметрами одним движением. Выше — ярче, правее — холоднее. Значок булавки закрепляет панель поверх окон. Правый клик на значке в трее открывает таймер и команды.

![Двухмерное поле](Field.png)

- **Основные** переключает язык панели. Имена собственных профилей, некоторые системные сообщения и мастер настройки сети могут оставаться на русском.
- **Сценарии** включает блокировку и выключение с Windows, перерывы, кино, подстройку к экрану, будильник, солнечное время и суточный график. По умолчанию новые автоматизации выключены. Будильнику нужен работающий ПК. Отключение при выходе зависит от доступности сети во время завершения Windows.
- **Профили** позволяет дублировать профиль и менять значок. Плавность в миллисекундах работает для совместимых устройств Yeelight LAN. Переходы по яркости и температуре выполняются последовательно.
- **Быстрый доступ** задаёт пять латинских букв в порядке отмены, избранного, временного света, сохранения и шайбы. Подсказки показывают заводские комбинации.
- **Устройства** показывает статистику с момента установки и даёт управление дополнительными лампами по IP. Мощность по умолчанию условно равна 5 Вт, задайте паспортное значение. Время и энергия оценочные.
- **Автоматизация** позволяет отложить AFK на 30 минут. Распознавание игр проверяет путь активного EXE в распространённых папках. Для других игр используйте ручной список.

[Телефон, Telegram, Home Assistant, CLI и восстановление](GUIDE.md)

## Управление в версии 1.2.0

| Жест | Результат |
| --- | --- |
| Caps + D | Питание с переподключением. Удержание не запускает других команд |
| Caps + колёсико | Яркость, с Shift — температура |
| Caps + Shift + A / S | Шаг яркости 1 % |
| Caps + Shift + Q / W или Z / X | Шаг температуры 50 К |
| Caps + C | Отменить текущее или последнее изменение. Пока Caps удерживается, серия команд отменяется целиком |
| Caps + V | Чередовать два любимых профиля. В «Быстром доступе» можно дополнительно включить двойной Caps |
| Caps + F | Сохранить новые уровни в списке профилей. Переименовать их можно в настройках |
| Caps + T | Временный максимум на 30 секунд. Повтор возвращает свет сразу. Ручная правка отменяет возврат |
| Caps + E | Открыть или закрыть шайбу на основном мониторе |

На шайбе нажмите для питания, крутите колесо для яркости. Чтобы поменять оттенок, удерживайте левую кнопку при прокрутке. Таймер сна на 15–90 минут доступен по правому клику на значке.

![Шайба](Dial.png)

- **Быстрый доступ** управляет новыми сочетаниями, парой любимых профилей, временем подсветки и границами яркости. Пользовательские привязки имеют приоритет. Перехват колеса действует только при удержании Caps. Игры с прямым вводом могут получить событие параллельно.
- **Программы** связывает профили с именами EXE. Включите режим активного окна и введите имя файла возле профиля. На иллюстрации приведён пример. Обычное расписание включать не требуется. После ручной правки приложение оставит свет в покое до смены окна.
- **Внешний вид** позволяет удерживать индикатор на экране до отпускания Caps и делать его компактнее в игре. Если выбрано скрытие на полном экране, оно имеет приоритет. Показ поверх эксклюзивного полноэкранного режима не гарантируется.
- **Автоматизация** учитывает воспроизведение, видимое через медиасеансы Windows, и активность XInput, если включена соответствующая опция. Не все плееры и контроллеры сообщают о ней. Ввод во время предупреждения «Я здесь» перезапускает отсчёт.
- При желании включите подстройку оттенка от 2700 до 5000 К вместе с яркостью, ограничение ночного включения до 15 % или подсказки по времени. «Мои привычки по часам» хранит только локальные сводные данные и последнее значение за час. После семи дней с ручными настройками в один и тот же час в «Профилях» появится предложение. Оно не применяется автоматически.

![Пример настройки программ](Apps.png)

## Свет в течение дня · 1.1.0

В **Настройки → Автоматизация** каждый переключатель работает отдельно. В новой установке автоматические режимы выключены.

- **Мой свет** запоминает последнюю подтверждённую ручную яркость и температуру. Кнопка в панели возвращает их после автоматических изменений.
- **Игровой режим** выбирает первый профиль, пока на переднем плане игра из списка EXE. Сворачивание возвращает прежний свет. Ручная правка имеет приоритет до смены окна.
- **Тёплый вечер** с 20 до 22 часов снижает температуру до 3000 К, сохраняя яркость. Более тёплый свет остаётся без изменений. В 7 утра возвращается прежний оттенок, если вечером свет не меняли вручную.
- **AFK** отсчитывает от 10 до 720 минут без ввода в Windows. По умолчанию 90 минут. Активная игра из списка или полноэкранное окно на основном экране откладывает отсчёт. Просмотр видео в окне и геймпад могут не считаться вводом. Приглушение и возврат света включаются отдельно. Вручную выключенная лампа останется выключенной.

В **Настройки → Внешний вид** настраивается индикатор основного экрана. Вторая шкала показывает оттенок от тёплого до холодного.

## Управление одной рукой

| Действие | Сочетание или жест |
| --- | --- |
| Включить или выключить | **Caps + D** или средняя кнопка по значку |
| Уменьшить / увеличить яркость | **Caps + A / S** или колёсико мыши над значком |
| Теплее / холоднее | **Caps + Q / W** (Й / Ц), **Caps + Z / X** или **Shift + колёсико** |
| Первые четыре профиля | **Caps + 1 / 2 / 3 / 4** |
| Выбрать точное значение | Левой кнопкой по значку, затем перетащить ползунок |
| Настроить сочетания или поставить их на паузу | Правой кнопкой по значку |

**Если связь пропала**, нажмите Caps + D один раз. В течение 15 секунд программа пытается восстановить связь. Она проверит состояние лампы и переключит питание. После тайм-аута нажмите сочетание заново.

Удерживайте Caps Lock вместе с нужной клавишей. По умолчанию через секунду регулировка ускоряется вдвое. Изменение яркости или температуры включает погашенную лампу. Диапазон яркости 1–100%, температуры 2700–6500 К.

Доступны профили «Игры», «Работа», «Вечер», «Ночь» и «Чтение». В настройках можно изменить шаг, переназначить клавиши, задать исключения для игр, включить экранный индикатор, создать профили по времени или приложению.

<details>
<summary>Настройка внешнего вида</summary>

<img src="appearance.png" width="610" alt="Настройки внешнего вида Mijia Tray и экранного индикатора">
</details>

<a id="help"></a>
## Если нет связи

| Симптом | Что проверить |
| --- | --- |
| ПК не видит точку лампы | Убедитесь, что лампа в режиме настройки. Если временная точка просто уснула, попробуйте один обычный перезапуск питания. Уже настроенная на роутер лампа может не показывать эту сеть. |
| «Нет однозначного профиля лампы» | Для прямого подключения Windows должна видеть один сохранённый профиль с префиксом `yeelink-light-lamp22_`. Проверьте текущую сеть и доступ Windows к сведениям о Wi-Fi. |
| Мастер не отправляет пароль | Проверьте модель, Ethernet, подсеть и поддержку Yeelight LAN на этой прошивке. Если уже была попытка отправки, сначала проверьте IP на роутере. Мастер блокирует автоматическую повторную отправку. |
| Лампа на роутере, но приложение не подключается | Запустите **Check-LAN.cmd** из папки программы. Проверьте доступ между Ethernet и Wi-Fi. Можно повторно открыть мастер с сохранённой привязкой и проверить новый IP без ввода пароля. |
| После отключения питания пропало управление | Откройте **Настройки → Диагностика**. Программа повторяет подключение и ищет новый IP. Опция «Восстановление LAN через miIO» помогает только при действующем токене и подтверждённой лампе. Если прошивка закрыла LAN и сменила токен, автоматическое восстановление может оказаться невозможным. |
| Не работает старое колёсико | Встроенный Bluetooth и приёмник мыши не поддерживаются как приёмники этого пульта. Экспериментальный модуль `FirstGen.cs` требует отдельного совместимого источника событий на COM-порту. В обычной установке он выключен. |

Приложение сохраняет настройки рядом с EXE. Пароль Wi-Fi мастер не записывает в файл. Токен miIO защищён Windows DPAPI для текущего пользователя. Не публикуйте папку целиком, файлы `lamp.dpapi`, `lamp.sha256`, `MijiaTray.json`, резервные копии или необработанные журналы. При сообщении о проблеме достаточно модели, прошивки, режима подключения и текста ошибки без сетевых данных.

<a id="build"></a>
## Сборка и тесты

Для необязательного модуля Bridge нужен .NET 11 SDK. Из папки проекта выполните `dotnet restore Bridge --locked-mode`, затем `dotnet publish Bridge -c Release --no-restore -o dist/Bridge`. Поместите папку Bridge рядом с MijiaTray.exe. Для тестов модуля служат `MijiaBridge.exe self-test` и `MijiaBridge.exe test-web`. Второй тест требует запущенную панель.

## Основной модуль

В Windows x64 распакуйте исходный код и запустите из папки проекта в PowerShell

```powershell
.\verify.cmd
```

Сценарий использует системный компилятор .NET Framework, собирает **MijiaTray.exe** и **RouterSetup.exe**, затем выполняет тесты интерфейса, сочетаний, повторов клавиш, восстановления подключения и локального хранения. Тесты не управляют лампой. Для отдельной сборки используйте `build.cmd` и `wizard.cmd`.

Проверка **Check-LAN.cmd** отдельно обращается к уже настроенной лампе и читает её состояние. На реальном устройстве проверены включение, яркость, температура, ползунки и автовключение с клавиатуры и колёсика. После сброса тестовую лампу удалось повторно подключить к роутеру через **RestoreLamp.exe**. Непрерывная работа 24/7 на всех прошивках не гарантируется.

<a id="english"></a>

## Mijia Tray 2.0.7 for Windows

During startup, the lamp may answer discovery before it accepts commands. Mijia Tray rechecks Yeelight LAN after a miIO timeout. If the router changed the lamp’s IP and Windows still has both addresses cached, the app checks the second address and verifies the device ID. A new pairing invalidates the previous fallback session.

**Caps + D** now waits up to 45 seconds for an offline LAN lamp and reads its power state before switching. The optional [light effect guard](GUIDE.en.md) runs while the PC is awake and connected.

**miIO limitation.** Yeelight LAN worked on the tested MJGJD02YL with firmware 20. After Wi-Fi setup, the lamp answered discovery but did not respond to authenticated miIO reads with the saved token. Automatic recovery may fail if the lamp closes TCP 55443 after a power outage.

[English website](https://zetzet44552178-afk.github.io/MijiaTray/en.html) · [Download for Windows x64](https://github.com/zetzet44552178-afk/MijiaTray/releases/latest/download/MijiaTray-win-x64.zip) · [Phone remote and integrations](GUIDE.en.md)

<img src="English.png" width="310" alt="Mijia Tray 2.0 virtual dial in English">

**Pad** lets you drag up to brighten and right to cool the light. Pin the panel to keep it visible. Use **Applications** for foreground profiles, **Routines** for daily schedules, and **Devices** for usage estimates and additional compatible LAN lamps. The optional Bridge includes CLI, browser controls, Telegram and a Home Assistant example. It requires ASP.NET Core Runtime 11 x64. These integrations require separate setup.

If upgrading, quit the tray app and back up your installation folder. Extract the full ZIP over the old files. Keep your local pairing files and MijiaTray.json. The build is unsigned.

**1.2.0** brings a virtual dial (Caps + E), Caps + mouse wheel for brightness, Shift for temperature, and fine steps with Caps + Shift plus A/S or Q/W. Hold Caps for multiple edits, then use Caps + C to undo them together. Caps + V switches favorites, Caps + F saves a profile and Caps + T temporarily boosts brightness. Foreground EXE profiles are under Программы. Optional media-aware idle protection uses Windows playback status and XInput. Direct input games may still receive wheel events.

**1.1.0** adds a two-scale indicator on the primary display. Under Настройки → Автоматизация, Мой свет recalls the last manual levels, Игровой режим follows foreground games listed by executable name, Тёплый вечер gradually warms the light from 8 to 10 pm, and AFK turns it off after a configurable idle period. Automatic modes are optional. Windowed video and controller input may count as idle.
## Xiaomi Mijia Monitor Light Bar 1S remote not working? What to do next

My **MJGJD02YL** came with a first-generation **MJGJD01YL** dial that never worked with it. I built Mijia Tray to control the lamp from Windows while gaming. If your remote is broken, missing or incompatible, you can use the keyboard, mouse wheel and tray sliders instead. The physical dial itself remains unpaired.

[Download Mijia Tray for Windows x64](https://github.com/zetzet44552178-afk/MijiaTray/releases/latest/download/MijiaTray-win-x64.zip) or run `verify.cmd` to build and test from source. To switch languages, open **Настройки → Основные**, enable **English interface**, then select **Сохранить**. The setup wizard and some diagnostics are in Russian. Tested on `yeelink.light.lamp22` firmware `2.1.7_0020`. No Mi Home account is needed for this setup.

**Before installing** check the lamp's power and fit two fresh AAA batteries. To pair a matching replacement 1S dial, power up the lamp, insert the batteries and hold the dial down for three seconds within the first minute. The light pulses when paired. See the [1S manual](https://manuals.plus/m/4995f008ac2dedaea8af57518c7cce021b828bb046ea8b39d5565ed1280c1887) and [illustrated guide](https://zetzet44552178-afk.github.io/MijiaTray/en.html). If your lamp already works through a router, keep that setup. A new installation cannot bind to an existing device using just its IP address.

1. Extract the archive to a writable folder. Connect the PC to the lamp's temporary `yeelink-light-lamp22_…` setup Wi-Fi. Open **MijiaTray.exe**, click the tray icon and try **Caps + D**.
2. For router mode, keep the PC connected over Ethernet to one private /24 network and Wi-Fi to the lamp. Exit the tray app and open **RouterSetup.exe**. Use a dedicated 2.4 GHz WPA2 network with a unique password. The setup access point is open, and **anyone who can reach the lamp's Yeelight LAN port can control it without authentication**. Never forward port 55443 to the internet.
3. Confirm only if you accept that provisioning may change the miIO token and recovery may require a factory reset. The wizard checks LAN control before sending credentials. If discovery fails, enter the lamp's IP from the router and click **Проверить IP**. Relaunch the tray app once verified. Keep the local pairing files private.
4. **Caps + A/S** dims or brightens. **Caps + Q/W** makes the light warmer or cooler. Hover over the tray icon and scroll for brightness, hold Shift and scroll for temperature, or middle-click to toggle power. Adjusting either slider wakes the light.

If disconnected, press **Caps + D** once. The app retries for up to 15 seconds and checks the actual power state before toggling. The request expires if the lamp stays offline.

### Russian labels you may see during setup

| Label | Meaning |
| --- | --- |
| В сети | Online |
| Яркость | Brightness (1–100%) |
| Температура света | Color temperature (2700–6500 K) |
| Игры / Работа / Вечер / Ночь / Чтение | Gaming / Work / Evening / Night / Reading |
| Настройки → Горячие клавиши | Settings → Hotkeys |
| Подключение / Диагностика | Connection / Diagnostics |
| Выход | Exit |

For router mode the PC needs one active private IPv4 Ethernet network with a gateway and subnet mask `255.255.255.0`. Keep `10.10.1.x` for direct setup. The lamp's router IP must not end in `.1`. Its Wi-Fi and the PC must be on the same subnet. Enter the **router's** SSID and password into the wizard. Click **Подключить лампу к роутеру** to request provisioning once. Once the lamp is paired, use `Check-LAN.cmd` to test the connection without changing the light. To update, exit Mijia Tray and replace only the distribution files, preserving your local pairing and settings.

This is an independent project. Compatibility depends on the lamp model, firmware and network. Automatic reconnection cannot guarantee recovery if the firmware disables LAN access and invalidates the miIO token.
