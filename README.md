# Listok

Лабораторная работа № 15. Текстовый редактор WPF и сервер активации ASP.NET Core. В редакции Professional доступны выбор шрифта, центрирование абзацев и счётчик символов.

## Запуск

Для сборки нужны Windows и .NET SDK 10. Для своего сервера создайте пару RSA-ключей из корня репозитория с помощью OpenSSL. Выполните эти команды один раз перед первой сборкой клиента.

```powershell
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out ActivationServer/private.pem
openssl pkey -in ActivationServer/private.pem -pubout -out Listok/public.pem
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
