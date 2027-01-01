PSYCHOTIC CONTROLS
Гироскоп геймпада в качестве джойстика с тремя осями: крен, тангаж, рыскание.
English version below.

ТРЕБОВАНИЯ
- Windows 10 или 11, 64 бита
- геймпад с гироскопом: DualSense, DualShock 4 или другой, поддерживаемый DS4Windows
Драйверы ViGEmBus и HidHide и программу DS4Windows устанавливает Setup Wizard.

ПЕРВЫЙ ЗАПУСК
1. Запустите PsychoticControls-Setup.exe и установите программу. Без установки: распакуйте
   архив целиком и запустите PsychoticControls.exe. Windows может предупредить
   о неизвестном издателе: программа не имеет платной цифровой подписи.
2. Выполните шаги вкладки Setup Wizard по порядку:
   1) Виртуальный геймпад Steam. Отключите Steam Input: он создаёт собственный геймпад
      и нарушает работу управления. Снимок экрана: setup\data\steam-input.png
      - Steam -> Settings (Настройки) -> Controller (Контроллер) -> Advanced Settings
        (Дополнительные настройки)
      - Enable Steam Input for Xbox controllers: отключить
      - PlayStation Controller Support: Not Enabled (Не включено)
      - переключатели для Switch Pro и generic controllers: отключить
      - если War Thunder запускается через Steam: Библиотека -> War Thunder -> Свойства ->
        Контроллер -> отключить Steam Input для игры
   2) Драйвер ViGEmBus. Загружается с официальной страницы и проверяется.
   3) DS4Windows. Устанавливается при отсутствии, включается передача данных гироскопа,
      добавляется профиль «WT Air Sim». Прежние настройки сохраняются в папке
      psychotic_backup_... рядом с настройками DS4Windows.
   4) Дублирование джойстиков. Программа определяет, видит ли игра физический геймпад
      вместе с виртуальным, и скрывает физический с помощью драйвера HidHide.
   5) Управление War Thunder. Укажите папку игры и нажмите «Открыть редактор управления».
      В редакторе нажмите «Применить» (добавится гироскоп), затем «Сохранить файл
      управления». Исходный файл не изменяется.
3. В игре откройте Управление -> Импорт из файла и выберите Psycho_controls_....blk
4. Наклоните геймпад: ручка и педали в левой панели должны двигаться. Запускайте
   программу до запуска игры.

В других играх назначьте оси вручную. Кнопка «Определить ось в игре» двигает только одну ось.
Действия Setup Wizard описаны в скриптах папки setup и доступны для проверки.

РЕДАКТОР УПРАВЛЕНИЯ WAR THUNDER
Вкладка War Thunder. Вверху выбирается исходный файл: текущее управление в игре или любой .blk.
- Слева список действий выбранной техники. Поиск понимает название, описание и клавишу.
- Справа схема клавиатуры, мыши и геймпада. Цвет показывает назначение:
  огонь, цели, движение, обзор, остальное. Щелчок по кнопке показывает её действия,
  а на схеме остаются только те, с которыми она нажимается вместе.
- Под схемой описание действия и его назначения: до трёх на действие. «Изменить» записывает
  следующее нажатие, сочетание удерживается целиком, Esc отменяет запись.
- У осей настраиваются стик, гироскоп или мышь, кнопки, инверсия, мёртвая зона, нелинейность,
  усиление, сдвиг центра и способ действия.
- «Быстрая настройка»: настроить гироскоп (полёт или обзор, отдельно для самолёта
  и вертолёта), взять готовую раскладку или поменять стики местами.
- «Совпадения»: кнопки, на которых сразу несколько действий, отдельно по каждой технике.
  Лишнее снимается крестиком. Не каждое совпадение является ошибкой.
- «Сохранить файл управления» создаёт Psycho_controls_{название}.blk в папке игры. Прежний
  файл с этим именем сохраняется с окончанием .old.
Долгое и двойное нажатие назначаются в самой игре, редактор их сохраняет.

РЕКАЛИБРОВКА ГИРОСКОПА
Если ручка смещается, когда геймпад неподвижен, положите его на стол и нажмите «Рекалибровка
гироскопа» под кнопкой «Сбросить в центр». Замер занимает две секунды без движения.

НАСТРОЙКА ОСИ
На карточке каждой оси выбирается, что и как она считывает.

Режим:
Угол      отклонение соответствует углу геймпада и сохраняется, пока он удерживается.
Скорость  отклонение соответствует скорости поворота геймпада.
Выкл      ось не используется.

Движение: наклон влево-вправо, наклон вперёд-назад или поворот. Любая ось может считывать
любое движение, в том числе одно и то же.

Относительно:
Геймпада  вращение вокруг осей самого геймпада: продольной, поперечной и перпендикулярной
          лицевой стороне. Положение относительно пола не учитывается.
Ручки     только для поворота: вокруг оси, которая при сбросе центра смотрела вверх и
          наклоняется вместе с геймпадом. Поворот вокруг вертикали тоже учитывается.
Мира      наклон относительно пола, поворот вокруг вертикали.

По умолчанию все три оси считаются относительно геймпада. В профилях, созданных раньше,
выбранный отсчёт сохраняется.

СБРОС В ЦЕНТР
По умолчанию: нажатие тачпада до щелчка. Изменяется на вкладке «Кнопки».

ПРОФИЛИ
Список профилей находится справа вверху. «Создать базовый пресет» добавляет профиль
«Самолёт: наклон» со значениями по умолчанию, существующие профили сохраняются.
Язык переключается рядом: RU / EN.

ДИАГНОСТИКА
Панель «Состояние» слева показывает каждый компонент и необходимое действие.
- Виртуальный джойстик: драйвер не установлен. Выполните шаг 2, затем перезагрузите компьютер.
- Окна Windows («Параметры», «Пуск», Магазин): пока такое окно активно, виртуальный джойстик
  отпущен, иначе Windows принимает его оси за нажатые курки и прокручивает списки.
- DS4Windows: не запущен. Нажмите «Запустить DS4Windows». Программа также запускает его
  при старте, это отключается на вкладке «Настройки».
- DS4Windows: выбран другой профиль. Для полётов выберите «WT Air Sim».
- Гироскоп: нет данных. Повторите шаг 3.
- Дублирование: обнаружено. Выполните шаг 4 и перезапустите игру.
- War Thunder: нужен перезапуск. Состав джойстиков изменился после запуска игры.
- Рыскание постепенно смещается. Положите геймпад на стол на несколько секунд
  и установите центр повторно.

УДАЛЕНИЕ
Установленная программа удаляется в параметрах Windows (Приложения). Видимость геймпада
восстанавливается автоматически. DS4Windows, ViGEmBus и HidHide удаляются отдельно.
Версия без установки:
1. На шаге 4 нажмите «Вернуть видимость геймпада»: без этого геймпад останется скрытым
   от игр.
2. Отключите «Запускать при входе в Windows», закройте программу и удалите папку.
По умолчанию программа запускается свёрнутой и при закрытии окна остаётся в области
уведомлений: двойной щелчок по значку открывает окно. Изменяется на вкладке «Настройки».
Настройки хранятся в файле settings.json рядом с программой.

------------------------------------------------------------------------------

Controller gyro as a three-axis joystick: roll, pitch, yaw.

REQUIREMENTS
- Windows 10 or 11, 64-bit
- a controller with a gyro: DualSense, DualShock 4 or another one supported by DS4Windows
Setup Wizard installs the ViGEmBus and HidHide drivers and DS4Windows.

FIRST RUN
1. Run PsychoticControls-Setup.exe and install the app. Without installation: unpack the
   whole archive and run PsychoticControls.exe. Windows may warn about an unknown
   publisher: the app has no paid code signature.
2. Complete the steps on the Setup Wizard tab in order:
   1) Steam virtual controller. Turn off Steam Input: it creates its own controller and
      interferes with the controls. Screenshot: setup\data\steam-input.png
      - Steam -> Settings -> Controller -> Advanced Settings
      - Enable Steam Input for Xbox controllers: off
      - PlayStation Controller Support: Not Enabled
      - switches for Switch Pro and generic controllers: off
      - if War Thunder is started through Steam: Library -> War Thunder -> Properties ->
        Controller -> disable Steam Input for the game
   2) ViGEmBus driver. Downloaded from the official page and verified.
   3) DS4Windows. Installed if missing, gyro output is turned on and the "WT Air Sim"
      profile is added. The previous settings are kept in a psychotic_backup_... folder
      next to the DS4Windows settings.
   4) Duplicate controllers. The app detects whether the game sees the physical controller
      along with the virtual one and hides the physical one with the HidHide driver.
   5) War Thunder controls. Select the game folder and press "Open the controls editor".
      In the editor press "Apply" (the gyro is added), then "Save the controls file".
      The original file is not changed.
3. In the game, open Controls -> Import from file and select Psycho_controls_....blk
4. Tilt the controller: the stick and pedals in the left panel should move. Start the app
   before starting the game.

In other games, bind the axes manually. "Identify axis in game" moves one axis only.
The setup actions are plain scripts in the setup folder and can be reviewed.

WAR THUNDER CONTROLS EDITOR
The War Thunder tab. Choose the original file at the top: the current in-game controls or any .blk.
- On the left: actions of the selected vehicle type. Search by name, description or key.
- On the right: a keyboard, mouse and controller diagram. The color shows the purpose:
  fire, targets, movement, view, other. Click a button to see its actions; the diagram
  then keeps only the buttons it is combined with.
- Below the diagram: the action description and up to three bindings. "Change" records the
  next press, hold all buttons for a combination, Esc cancels.
- Axes: stick, gyro or mouse, buttons, inversion, dead zone, nonlinearity, multiplier,
  center offset and the way the deflection works.
- "Quick setup": set up the gyro (flight or view, separately for planes and
  helicopters), take the ready-made layout or swap the sticks.
- "Overlaps": buttons with several actions at once, listed for each vehicle type. The cross
  removes a binding. Not every overlap is a mistake.
- "Save the controls file" creates Psycho_controls_{name}.blk in the game folder. The previous
  file with this name is kept with the .old ending.
Long and double presses are assigned in the game itself, the editor keeps them.

GYRO RECALIBRATION
If the stick drifts while the controller is still, put the controller on a table and press
"Recalibrate gyro" below "Re-center now". The measurement takes two seconds without movement.

AXIS SETUP
Each axis card sets what the axis reads and how.

Mode:
Angle   deflection follows the controller angle and is held for as long as you hold it.
Speed   deflection follows the rotation speed of the controller.
Off     the axis is not used.

Movement: tilt left-right, tilt forward-back or turn. Any axis can read any movement, two
axes can read the same one.

Relative to:
Controller  rotation around the controller's own axes: long, cross and perpendicular to its
            face. Its position relative to the floor is ignored.
Handle      turn only: around the axis that pointed up at re-centering and tilts with the
            controller. Turning around the vertical also counts.
World       tilt relative to the floor, turn around the vertical.

By default all three axes are relative to the controller. Profiles created earlier keep the
frame they had.

RE-CENTER
Default: press the touchpad until it clicks. Change it on the Buttons tab.

PROFILES
The profile list is at the top right. "Create basic preset" adds the "Aircraft: tilt"
profile with default values, existing profiles are kept.
The language switch is next to it: RU / EN.

DIAGNOSTICS
The Status panel on the left shows every component and the action required.
- Virtual controller: no driver. Complete step 2, then restart the computer.
- Windows screens (Settings, Start, Store): while one is active, the virtual joystick is
  released, otherwise Windows reads its axes as pressed triggers and scrolls the lists.
- DS4Windows: not running. Press "Start DS4Windows". The app also starts it at launch,
  this can be turned off on the Settings tab.
- DS4Windows: another profile is selected. Select "WT Air Sim" for flying.
- Gyro: no data. Repeat step 3.
- Duplicates: detected. Complete step 4 and restart the game.
- War Thunder: restart needed. The set of controllers changed after the game started.
- Yaw drifts gradually. Leave the controller on a table for a few seconds and re-center.

REMOVAL
The installed app is removed in Windows settings (Apps). The controller becomes visible
again automatically. DS4Windows, ViGEmBus and HidHide are removed separately.
Version without installation:
1. In step 4, press "Make the controller visible again": otherwise the controller stays
   hidden from games.
2. Turn off "Start with Windows", close the app and delete the folder.
By default the app starts minimized and stays in the tray when the window is closed:
double-click the icon to open the window. Change it on the Settings tab.
Settings are stored in settings.json next to the app.
