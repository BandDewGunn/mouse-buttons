# Кнопки мыши

Программа для Windows переназначает переднюю и заднюю боковые кнопки мыши. Она работает в трее и запускается вместе с Windows.

## Установка из GitHub

Откройте PowerShell и выполните:

```powershell
irm https://raw.githubusercontent.com/BandDewGunn/mouse-buttons/main/install.ps1 | iex
```

Установщик спросит, для кого ставить программу:

- для всех пользователей этого компьютера
- или для одного пользователя из списка

Для всех пользователей и для чужого профиля Windows запросит права администратора.

После установки команда `mousebuttons` доступна в новом окне PowerShell.

## Обновления

Проверить, есть ли новая версия на GitHub:

```powershell
mousebuttons check
```

Скачать и установить обновление:

```powershell
mousebuttons update
```

Показать установленную версию:

```powershell
mousebuttons version
```

То же самое можно сделать без установленной команды:

```powershell
irm https://raw.githubusercontent.com/BandDewGunn/mouse-buttons/main/update.ps1 | iex
```

Только проверка:

```powershell
& ([scriptblock]::Create((irm https://raw.githubusercontent.com/BandDewGunn/mouse-buttons/main/update.ps1))) -Check
```

## Удаление

```powershell
mousebuttons uninstall
```

Назначения клавиш в профиле пользователя при удалении сохраняются.

## Релиз

Установка и обновление берут архив `MouseButtons-win-x64.zip` из последнего GitHub Release. Release собирается workflow при пуше тега `v*`, например `v4.0.0`.
