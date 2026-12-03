# Локальный симулятор оплаты улыбкой

Симулятор создаёт тестовые события оплаты с идентификатором покупки и датой. Принимает запросы на `127.0.0.1` и сохраняет события в SQLite. Прогресс дела, монеты и бонусы обрабатывает Unity.

## Запуск

Из корня репозитория выполните команду с Python 3.10 или новее. Дополнительные пакеты не требуются.

```powershell
python backend/payments.py
```

Данные сохраняются в `backend/.local/payments.sqlite3` и доступны после перезапуска. Параметр `--db` задаёт путь к другой базе, а `--port` меняет порт.

## Проверка API в PowerShell

```powershell
$api = 'http://127.0.0.1:8787'
Invoke-RestMethod "$api/health"

$first = @{ purchase_id = 'demo-cafe-01'; occurred_at = '2026-12-03T10:00:00+09:00' } | ConvertTo-Json
$second = @{ purchase_id = 'demo-shop-02'; occurred_at = '2026-12-07T11:00:00+09:00' } | ConvertTo-Json
Invoke-RestMethod "$api/payments" -Method Post -ContentType 'application/json' -Body $first
Invoke-RestMethod "$api/payments" -Method Post -ContentType 'application/json' -Body $first
Invoke-RestMethod "$api/payments" -Method Post -ContentType 'application/json' -Body $second
Invoke-RestMethod "$api/payments?after=0" | ConvertTo-Json -Depth 5
```

Первый запрос для покупки возвращает `201 Created`, а точный повтор возвращает то же событие с `200 OK`. Повтор идентификатора с другой датой или временем возвращает `409 Conflict`. Лента отдаёт до 100 событий за запрос в порядке `event_id`. Для запроса следующей страницы передайте полученный `next_cursor` в параметре `after`.

## Будущее подключение к Unity

Мобильное демо сейчас вызывает встроенный симулятор. При подключении транспорта прочитайте ленту событий, разберите `payment_date` в формате `yyyy-MM-dd` и передайте дату в `GameManager.Instance.FirstCase.RegisterSmilePayment(date)` на основном потоке Unity. Поле `payment_date` сохраняет дату в часовом поясе самой покупки. Для фиксации обработки сохраните `event_id` после успешного приёма или известного повтора. При `SaveFailed` повторите обработку события с прежним курсором.

Встроенная кнопка демо может перенести ход в следующую неделю. Метод приёма событий транспорта ожидает покупки с даты подключения и по сегодняшний день, поэтому для его проверки используйте события уже наступивших дат.
