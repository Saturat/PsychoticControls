# Psychotic Controls

Гироскоп геймпада в качестве джойстика с тремя осями: крен, тангаж, рыскание. Для War Thunder и авиасимуляторов.

[English](#english) · [Скачать / Download](../../releases/latest)

![Оси](docs/axes.png)

## Возможности

- Три независимые оси. Режим каждой: наклон, скорость или выключена.
- Чувствительность, мёртвая зона, кривая отклика, плавность и предел для каждой оси.
- Сброс центра и пауза гироскопа на любую кнопку, сочетание или клавишу.
- Профили с сохранением в файл.
- Setup Wizard: устанавливает ViGEmBus, DS4Windows и HidHide, находит дублирование джойстиков и создаёт файл управления War Thunder на основе вашего. Исходный файл не изменяется.
- Панель состояния: показывает, что не так и что с этим делать.
- Русский и английский язык.

## Установка

1. Скачайте `PsychoticControls-Setup.exe` со страницы [релизов](../../releases/latest) и запустите. Права администратора не требуются. Windows может предупредить о неизвестном издателе: программа не имеет платной цифровой подписи.
2. При первом запуске откроется Setup Wizard. Выполните его шаги по порядку.
3. В War Thunder откройте Управление → Импорт из файла и выберите `Psycho_controls_….blk`.

![Setup Wizard](docs/wizard.png)

**Требования:** Windows 10 или 11 (64 бита), геймпад с гироскопом: DualSense, DualShock 4 или другой, поддерживаемый DS4Windows.

Подробная инструкция и диагностика: [README.txt](README.txt).

## English

Controller gyro as a three-axis joystick: roll, pitch and yaw. For War Thunder and flight simulators.

**Features:** three independent axes with tilt, speed or off mode; sensitivity, dead zone, response curve, smoothing and limit per axis; re-center and pause on any button or key; profiles; a status panel that shows what is wrong and how to fix it. Setup Wizard installs ViGEmBus, DS4Windows and HidHide, detects duplicate controllers and creates a War Thunder controls file based on yours without changing the original.

**Install**

1. Download `PsychoticControls-Setup.exe` from [Releases](../../releases/latest) and run it. Administrator rights are not required. Windows may warn about an unknown publisher: the app has no paid code signature.
2. Setup Wizard opens on the first launch. Complete its steps in order.
3. In War Thunder, open Controls → Import from file and select `Psycho_controls_….blk`.

**Requirements:** Windows 10 or 11 (64-bit), a controller with a gyro: DualSense, DualShock 4 or another one supported by DS4Windows.

Full guide and diagnostics: [README.txt](README.txt).

## Сборка / Build

```powershell
.\build.ps1   # dist\PsychoticControls-Setup.exe, dist\PsychoticControls-portable.zip
.\test.ps1
```

Требуется Visual Studio или Build Tools. / Visual Studio or Build Tools is required.

Сторонние компоненты / Third-party components: [THIRD-PARTY.txt](THIRD-PARTY.txt).
