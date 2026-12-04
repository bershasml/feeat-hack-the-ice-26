package ru.bureausmiles.notifications;

import org.json.JSONException;
import org.json.JSONObject;
import java.util.concurrent.TimeUnit;

final class BureauWidgetState {
    final String title;
    final String progress;
    final String action;
    final String route;
    final int portrait;

    private BureauWidgetState(String title, String progress, String action, String route, int portrait) {
        this.title = title;
        this.progress = progress;
        this.action = action;
        this.route = route;
        this.portrait = portrait;
    }

    static boolean validRoute(String route) {
        return "case".equals(route) || "benefit".equals(route) || "puzzles".equals(route) || "cabinet".equals(route);
    }

    static BureauWidgetState select(String json, long lastActivity, long now) {
        try {
            JSONObject state = new JSONObject(json);
            if (state.optInt("schemaVersion") == 1) {
                return fromSnapshot(state, lastActivity, now);
            }
        } catch (JSONException missingSnapshot) {
            // До первого запуска показываем приглашение в Бюро
        }
        return welcome();
    }

    private static BureauWidgetState fromSnapshot(JSONObject state, long lastActivity, long now) {
        if (state.optBoolean("demoRewardReady")) {
            return new BureauWidgetState("Лупик: есть награда!", "Тестовые бонусы Спасибо", "Открыть «Бонусы»", "benefit", R.drawable.bureau_lupik_happy);
        }
        if (state.optBoolean("rewardReady")) {
            return new BureauWidgetState("Лупик: дело раскрыто!", "Доступны монеты и опыт", "Забрать награду", "case", R.drawable.bureau_lupik_happy);
        }
        if (lastActivity > 0 && now - lastActivity >= TimeUnit.DAYS.toMillis(3)) {
            return new BureauWidgetState("Лупик: давно не виделись!", "Головоломки бесплатны", "Поиграть", "puzzles", R.drawable.bureau_lupik_thinking);
        }
        if (state.optBoolean("caseCompleted")) {
            int installed = state.optInt("installedDecorations");
            int owned = state.optInt("ownedDecorations");
            String progress = owned > 0 ? "Установлено: " + installed + " из " + owned : "Монеты: " + state.optInt("coins");
            return new BureauWidgetState("Лупик: пора в кабинет", progress, "Обустроить кабинет", "cabinet", R.drawable.bureau_lupik_confident);
        }
        if (state.optString("caseKey", "").isEmpty()) {
            return welcome();
        }

        int clues = state.optInt("clues");
        int requiredClues = state.optInt("requiredClues", 3);
        int days = state.optInt("paymentDays");
        int requiredDays = state.optInt("requiredPaymentDays", 3);
        int requiredPromoDays = state.optInt("requiredPromoPaymentDays", 3);
        int promoDays = state.optInt("promoPaymentDays");
        if (days > 0) {
            boolean needPayment = state.optBoolean("promoNeedsPayment");
            String title = days >= requiredDays && clues >= requiredClues
                ? "Лупик: пора закрывать дело" : "Лупик: дело продвигается";
            return new BureauWidgetState(title, "Демодни: " + promoDays + "/" + requiredPromoDays
                + " · Улики: " + clues + "/" + requiredClues,
                needPayment ? "Открыть «Бонусы»" : "Открыть дело", needPayment ? "benefit" : "case",
                R.drawable.bureau_lupik_confident);
        }
        return new BureauWidgetState("Лупик: ищем зацепки", "Улики: " + clues + " из " + requiredClues,
            "Открыть дело", "case", R.drawable.bureau_lupik_thinking);
    }

    private static BureauWidgetState welcome() {
        return new BureauWidgetState("Лупик: Бюро ждёт тебя", "Детектив, у нас новое дело",
            "Начать расследование", "case", R.drawable.bureau_lupik_confident);
    }
}
