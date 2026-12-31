# Psychotic Controls

Гироскоп геймпада в качестве джойстика с тремя осями: крен, тангаж, рыскание. Для War Thunder и авиасимуляторов.

[English](#english) · [Скачать / Download](../../releases/latest)

![Оси](docs/axes.png)

## Возможности

- Три независимые оси. Режим каждой: наклон, скорость или выключена.
- Чувствительность, мёртвая зона, кривая отклика, плавность и предел для каждой оси.
- Сброс центра и пауза гироскопа на любую кнопку, сочетание или клавишу.
- Профили с сохранением в файл.
- Setup Wizard: устанавливает ViGEmBus, DS4Windows и HidHide, находит дублирование джойстиков.
- Редактор управления War Thunder: все кнопки, оси и настройки на схеме клавиатуры, мыши и геймпада, описание каждого действия, список совпадений клавиш, поиск и отмена. Добавляет гироскоп к вашему управлению. Исходный файл не изменяется.
- Панель состояния: показывает, что не так и что с этим делать.
- Русский и английский язык.

## Установка

1. Скачайте `PsychoticControls-Setup.exe` со страницы [релизов](../../releases/latest) и запустите. Права администратора не требуются. Windows может предупредить о неизвестном издателе: программа не имеет платной цифровой подписи.
2. При первом запуске откроется Setup Wizard. Выполните его шаги по порядку.
3. На вкладке War Thunder нажмите «Применить», затем «Сохранить файл управления»: к вашему управлению добавится гироскоп.
4. В War Thunder откройте Управление → Импорт из файла и выберите `Psycho_controls_….blk`.

![Редактор управления War Thunder](docs/editor.png)

![Setup Wizard](docs/wizard.png)

**Требования:** Windows 10 или 11 (64 бита), геймпад с гироскопом: DualSense, DualShock 4 или другой, поддерживаемый DS4Windows.

Подробная инструкция и диагностика: [README.txt](README.txt).

## English

Controller gyro as a three-axis joystick: roll, pitch and yaw. For War Thunder and flight simulators.

**Features:** three independent axes with tilt, speed or off mode; sensitivity, dead zone, response curve, smoothing and limit per axis; re-center and pause on any button or key; profiles; a status panel that shows what is wrong and how to fix it. Setup Wizard installs ViGEmBus, DS4Windows and HidHide, and detects duplicate controllers. War Thunder controls editor: every button, axis and setting on a keyboard, mouse and controller diagram, a description of each action, a list of key overlaps, search and undo; it adds the gyro to your controls without changing the original file.

**Install**

1. Download `PsychoticControls-Setup.exe` from [Releases](../../releases/latest) and run it. Administrator rights are not required. Windows may warn about an unknown publisher: the app has no paid code signature.
2. Setup Wizard opens on the first launch. Complete its steps in order.
3. On the War Thunder tab press “Apply”, then “Save the controls file”: the gyro is added to your controls.
4. In War Thunder, open Controls → Import from file and select `Psycho_controls_….blk`.

**Requirements:** Windows 10 or 11 (64-bit), a controller with a gyro: DualSense, DualShock 4 or another one supported by DS4Windows.

Full guide and diagnostics: [README.txt](README.txt).

## Сборка / Build

```powershell
.\build.ps1   # dist\PsychoticControls-Setup.exe, dist\PsychoticControls-portable.zip
.\test.ps1
```

Требуется Visual Studio или Build Tools. / Visual Studio or Build Tools is required.

## Лицензия / License

[MIT](LICENSE): программу можно использовать, изменять и распространять с указанием автора. / Free to use, modify and distribute with attribution.

Сторонние компоненты / Third-party components: [THIRD-PARTY.txt](THIRD-PARTY.txt).

Неофициальный проект, не связан с Gaijin Entertainment. / Unofficial project, not affiliated with Gaijin Entertainment.
