# Mijia Tray · Xiaomi Mijia Monitor Light Bar 1S (MJGJD02YL)

**Сломался пульт Xiaomi Mijia Monitor Light Bar 1S — что делать?** Если шайба не реагирует, проверьте батарейки и привязку. Если пульт сломан, потерялся или оказался от другой модели, Mijia Tray позволяет управлять лампой из Windows. На совместимой прошивке можно обойтись без Mi Home и китайского аккаунта.

**[Скачать для Windows x64](https://github.com/zetzet44552178-afk/MijiaTray/releases/latest/download/MijiaTray-win-x64.zip)** · [Проверить пульт](https://zetzet44552178-afk.github.io/MijiaTray/#check) · [Подключить лампу](#setup) · [Нет связи](#help)

**Xiaomi Mijia Monitor Light Bar 1S remote not working?** [Here’s what to do if the dial stops responding](https://zetzet44552178-afk.github.io/MijiaTray/en.html). Control power, brightness and color temperature from Windows using the tray icon or hotkeys. The app has a Russian interface. [English setup guide](#english) · [Download ZIP](https://github.com/zetzet44552178-afk/MijiaTray/releases/latest/download/MijiaTray-win-x64.zip)

<p>
  <img src="dark.png" width="46%" alt="Mijia Tray в тёмной теме — яркость, температура и пять профилей">
  <img src="light.png" width="46%" alt="Светлая тема панели управления лампой Xiaomi 1S">
</p>

## Почему я сделал Mijia Tray

У меня пульт не работал с первого дня. Лампа оказалась **1S (MJGJD02YL)**, а в комплекте было колёсико от первого поколения **MJGJD01YL**. С моей лампой оно так и не заработало. Mi Home попросил китайский номер телефона. А я просто хотел вечером включить свет одной рукой, не сворачивая игру.

Поэтому я сделал себе пульт для Windows. Теперь я включаю свет с клавиатуры, кручу колёсико мыши над значком в трее и выбираю профиль под игру или чтение. Выкладываю проект для тех, кто оказался в похожей ситуации.

> Проверено на одной **Xiaomi Mijia Monitor Light Bar 1S**, модель **MJGJD02YL**, идентификатор `yeelink.light.lamp22`, прошивка `2.1.7_0020`. Интерфейс на русском. Поддержка других моделей и прошивок не проверена. Приложение заменяет функции пульта на ПК. Оно не чинит физическое колёсико и не связывает пульт первого поколения с 1S.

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

В Windows x64 распакуйте исходный код и запустите из папки проекта в PowerShell

```powershell
.\verify.cmd
```

Сценарий использует системный компилятор .NET Framework, собирает **MijiaTray.exe** и **RouterSetup.exe**, затем выполняет тесты интерфейса, сочетаний, повторов клавиш, восстановления подключения и локального хранения. Тесты не управляют лампой. Для отдельной сборки используйте `build.cmd` и `wizard.cmd`.

Проверка **Check-LAN.cmd** отдельно обращается к уже настроенной лампе и читает её состояние. На реальном устройстве проверены включение, яркость, температура, ползунки и автовключение с клавиатуры и колёсика. Полный цикл новой версии мастера с заводским сбросом и повторным переходом на роутер не повторялся. Непрерывная работа 24/7 на всех прошивках не гарантируется.

<a id="english"></a>
## Xiaomi Mijia Monitor Light Bar 1S remote not working? What to do next

My **MJGJD02YL** came with a first-generation **MJGJD01YL** dial that never worked with it. I built Mijia Tray to control the lamp from Windows while gaming. If your remote is broken, missing or incompatible, you can use the keyboard, mouse wheel and tray sliders instead. The physical dial itself remains unpaired.

[Download Mijia Tray for Windows x64](https://github.com/zetzet44552178-afk/MijiaTray/releases/latest/download/MijiaTray-win-x64.zip) or run `verify.cmd` to build and test from source. The UI is in Russian. Tested on `yeelink.light.lamp22` firmware `2.1.7_0020`. No Mi Home account is needed for this setup.

**Before installing** check the lamp's power and fit two fresh AAA batteries. To pair a matching replacement 1S dial, power up the lamp, insert the batteries and hold the dial down for three seconds within the first minute. The light pulses when paired. See the [1S manual](https://manuals.plus/m/4995f008ac2dedaea8af57518c7cce021b828bb046ea8b39d5565ed1280c1887) and [illustrated guide](https://zetzet44552178-afk.github.io/MijiaTray/en.html). If your lamp already works through a router, keep that setup. A new installation cannot bind to an existing device using just its IP address.

1. Extract the archive to a writable folder. Connect the PC to the lamp's temporary `yeelink-light-lamp22_…` setup Wi-Fi. Open **MijiaTray.exe**, click the tray icon and try **Caps + D**.
2. For router mode, keep the PC connected over Ethernet to one private /24 network and Wi-Fi to the lamp. Exit the tray app and open **RouterSetup.exe**. Use a dedicated 2.4 GHz WPA2 network with a unique password. The setup access point is open, and **anyone who can reach the lamp's Yeelight LAN port can control it without authentication**. Never forward port 55443 to the internet.
3. Confirm only if you accept that provisioning may change the miIO token and recovery may require a factory reset. The wizard checks LAN control before sending credentials. If discovery fails, enter the lamp's IP from the router and click **Проверить IP**. Relaunch the tray app once verified. Keep the local pairing files private.
4. **Caps + A/S** dims or brightens. **Caps + Q/W** makes the light warmer or cooler. Hover over the tray icon and scroll for brightness, hold Shift and scroll for temperature, or middle-click to toggle power. Adjusting either slider wakes the light.

If disconnected, press **Caps + D** once. The app retries for up to 15 seconds and checks the actual power state before toggling. The request expires if the lamp stays offline.

### Using the Russian interface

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
