# Listok

Лабораторная работа № 15. Текстовый редактор WPF и сервер активации ASP.NET Core. В редакции Professional доступны полужирное, курсивное и подчёркнутое начертания, а также выравнивание абзацев по левому краю, по правому краю и по центру.

## Запуск

Для сборки нужны Windows и .NET SDK 10. При первой сборке создаётся пара ключей RSA. При следующих сборках проект использует сохранённый приватный ключ. В Visual Studio откройте Listok/Listok.slnx и запустите ActivationServer, затем Listok. Для запуска сервера из терминала выполните команду из корня репозитория.

```powershell
dotnet run --project ActivationServer
```

В другом терминале запустите клиент из корня репозитория.

```powershell
dotnet run --project Listok
```

При первом запуске сервер создаёт десять ключей в базе SQLite. Чтобы выбрать ключ, выполните запрос в базе `ActivationServer/licenses.db`.

```sql
SELECT ProductKey FROM ProductKeys WHERE HardwareId IS NULL LIMIT 1;
```

В редакторе нажмите «Активировать Pro» и введите полученный ключ. Для привязки лицензии нужен доступный серийный номер системной платы.

Исходный редактор — [ReyRom-Edu/Listok](https://github.com/ReyRom-Edu/Listok).
