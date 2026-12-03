using System;
using TMPro;
using Ulybograd.Features.Case;
using Ulybograd.Features.MiniGames;
using UnityEngine;

namespace DeloUlybki.City
{
    public sealed partial class UIManager
    {
        private float DrawCaseRoom()
        {
            var info = CityLocations.Get(location);
            Heading(info.Name);
            kit.Button(Row("MapBack", 56, 44), "К карте", () => Navigate(ScreenView.Map));
            float y = DrawRoomScene(114);
            if (!roomDialogueHidden) y = DrawDialogue(y);

            switch (location)
            {
                case CityLocation.Bureau: y = DrawBureau(y); break;
                case CityLocation.Cafe: y = DrawCafe(y); break;
                case CityLocation.Shop: y = DrawShop(y); break;
                case CityLocation.EcoPark: y = DrawPark(y); break;
            }
            return DrawCaseStatus(y + 4);
        }

        private float DrawRoomScene(float y)
        {
            var room = Panel(page, "Interior", y, 130, RoomTint(location), false);
            Sprite face = CityIcons.Art(CityPeople.Portrait(location));
            if (face != null) Pic(AtRight(room, "Resident", 14, 18, 91, 91), face, Color.white);
            string prop;
            switch (location)
            {
                case CityLocation.Cafe: prop = "Стойка бариста"; break;
                case CityLocation.Shop: prop = "Касса и каталог"; break;
                case CityLocation.EcoPark: prop = "Доска объявлений"; break;
                default: prop = "Рабочий стол детектива"; break;
            }
            var image = At(room, "Furnishing", 20, 8, 88, 72);
            Sprite illustration = location == CityLocation.Cafe ? CityIcons.MiniGameArt("cafe") :
                location == CityLocation.Bureau ? CityIcons.MiniGameArt("desk") : null;
            if (illustration != null) Pic(image, illustration, Color.white);
            else IconCenter(image, CityIcons.GlyphOf(location), Color.white, 58);
            if (location == CityLocation.Bureau && !string.IsNullOrEmpty(firstCase.EquippedItemId))
                DrawItemArt(At(room, "EquippedDecoration", 113, 22, 65, 58), firstCase.EquippedItemId);
            var sign = Slot(room, "SceneName", 81, 35, 15, 113);
            Write(sign, prop, 16, true, kit.Ink, TextAlignmentOptions.Left);
            return y + 145;
        }

        private Color RoomTint(CityLocation room)
        {
            switch (room)
            {
                case CityLocation.Cafe: return GoldFill;
                case CityLocation.Shop: return Pastels[4];
                case CityLocation.EcoPark: return SoftGreen;
                default: return HeroFill;
            }
        }

        private float DrawDialogue(float y)
        {
            bool storyIntro = location == CityLocation.Cafe && firstCase.Stage == CaseStage.Intro;
            float height = storyIntro ? 151 : 126;
            var speech = Panel(page, "Dialogue", y, height, Color.white, true);
            Say(speech, 10, 24, storyIntro ? "Главный детектив" : CityPeople.Role(location), 16, true, kit.Accent);
            Say(speech, 35, storyIntro ? 68 : 45, RoomDialogue(), 15, false, kit.Ink);
            kit.Button(Slot(speech, "SkipDialogue", height - 43, 33, 20, 20), "Пропустить реплику", () =>
            {
                roomDialogueHidden = true;
                RenderPage();
            }, false, 13);
            return y + height + 14;
        }

        private string RoomDialogue()
        {
            int clues = firstCase.MissionsCompleted;
            switch (location)
            {
                case CityLocation.Cafe:
                    if (firstCase.Stage == CaseStage.Intro)
                        return "Странное дело. Сегодня утром в городе пропали улыбки. В кафе нашли записку. Осмотрим стойку?";
                    if (clues == 2) return "В записке было приглашение на праздник. Теперь все знают, где искать улыбки!";
                    if (clues == 1) return "Узнаю кошелёк. Его владелец оставлял объявления в экопарке.";
                    if (firstCase.Stage == CaseStage.FirstMission) return "Один гость забыл вещи. Посмотри, что осталось рядом со стойкой.";
                    return "Ключ лежал рядом с чашкой. Посмотри, что ещё осталось на стойке.";
                case CityLocation.Shop:
                    if (clues == 2) return "Дело раскрыто. На полке появилась фирменная кружка кафе.";
                    if (clues == 1) return "В коллекции уже одна отметка. За вторую улику кафе дарит кружку.";
                    return "На монеты бюро можно купить лампу и поставить её на рабочий стол.";
                case CityLocation.EcoPark:
                    if (clues == 2) return "Вот и разгадка. Праздник в парке вернул городу улыбки.";
                    if (clues == 1) return "На доске зашифровано слово. По нему мы найдём последнее послание.";
                    return "На доске каждую неделю новый шифр. Попробуешь разгадать?";
                default:
                    if (clues == 2) return "Обе улики на доске. Мы нашли приглашение на праздник улыбок.";
                    if (clues == 1) return "Первая улика на доске. Заглянем в экопарк, когда откроется второе задание.";
                    return "На доске пока пусто. В кафе есть первая зацепка.";
            }
        }

        private float DrawBureau(float y)
        {
            var board = Panel(page, "Evidence", y, 122, Color.white, true);
            Say(board, 9, 28, "Доска улик", 19, true, kit.Ink);
            Say(board, 43, 28, firstCase.MissionsCompleted >= 1 ? "1. Кошелёк гостя кафе" : "1. Находка в кафе ещё не найдена",
                14, false, BodyText);
            Say(board, 76, 30, firstCase.MissionsCompleted >= 2 ? "2. Слово «УЛИКА» и приглашение на праздник" : "2. Финальная улика ещё не найдена",
                14, false, BodyText);
            y += 134;
            kit.Button(Row("ActiveCase", y, 52), "Открыть дело", () => Navigate(ScreenView.Tasks), true);
            kit.Button(Row("BureauGames", y + 62, 50), "Выбрать мини-игру", () => Navigate(ScreenView.Puzzles));
            kit.Button(Row("BenefitsShelf", y + 122, 50), firstCase.Stage == CaseStage.RewardReady ? "Забрать награду" : "Полка наград · Выгода",
                () => Navigate(ScreenView.Benefit));
            kit.Button(Row("BureauLevel", y + 182, 50), $"Уровень {quests.Level} · Достижения", ShowAchievements);
            y += 248;
            return DrawInventory(y);
        }

        private float DrawCafe(float y)
        {
            bool story = firstCase.Stage == CaseStage.Intro || firstCase.Stage == CaseStage.FirstMission;
            string title = firstCase.Stage == CaseStage.Intro ? "Найти предметы на стойке" :
                firstCase.Stage == CaseStage.FirstMission ? "Миссия 1 · Найти первую улику" : "Играть в «Найди на картинке»";
            Action action = story ? StartStoryPuzzle : () => StartFreePuzzle(CaseMiniGame.HiddenObjects);
            kit.Button(Row("FindObjects", y, 57), title, action, true);
            kit.Button(Row("CafeOffer", y + 68, 49), "Предложение кафе · 50 тестовых бонусов",
                () => Navigate(ScreenView.Benefit));
            return y + 131;
        }

        private float DrawShop(float y)
        {
            int coins = game.Wallet.Balance;
            Say(page, y, 29, "Каталог", 21, true, kit.Ink);
            Say(page, y + 33, 29, $"Баланс: {coins} игровых монет", 15, true, kit.Accent);
            y += 72;
            foreach (CaseShopItem item in BureauCaseService.Catalog)
            {
                bool owned = firstCase.OwnsItem(item.Id);
                var card = DrawItem(item, y, owned, 138);
                int missing = item.Price - coins;
                if (owned)
                    kit.Button(Slot(card, "Inventory", 91, 38), "Применить в бюро", () => OpenBuilding(CityLocation.Bureau));
                else if (missing > 0)
                    kit.Button(Slot(card, "Earn", 91, 38), $"Не хватает {missing} · Заработать монеты", () => Navigate(ScreenView.Puzzles));
                else
                    kit.Button(Slot(card, "Buy", 91, 38), $"Купить за {item.Price} монет",
                        () => ApplyCaseResult(firstCase.BuyItem(item.Id), "Покупка в инвентаре бюро."), true);
                y += 150;
            }
            kit.Button(Row("PartnerCollection", y, 53), $"Секретная коллекция · {firstCase.PartnerProgress} из {BureauCaseService.PartnerTarget} улик",
                () => Navigate(ScreenView.Collection), true);
            return y + 67;
        }

        private float DrawInventory(float y)
        {
            Say(page, y, 33, "Инвентарь и рабочий стол", 20, true, kit.Ink);
            y += 42;
            bool hasItems = false;
            foreach (var item in BureauCaseService.Catalog)
            {
                if (!firstCase.OwnsItem(item.Id)) continue;
                y = DrawOwnedItem(item, y);
                hasItems = true;
            }
            if (firstCase.OwnsItem(BureauCaseService.PartnerItem.Id))
            {
                y = DrawOwnedItem(BureauCaseService.PartnerItem, y);
                hasItems = true;
            }
            if (!hasItems)
            {
                Say(page, y, 38, "На рабочем столе пока нет предметов.", 15, false, BodyText);
                y += 45;
            }
            kit.Button(Row("GoToShop", y, 49), "В магазин", () => OpenBuilding(CityLocation.Shop));
            return y + 65;
        }

        private float DrawOwnedItem(CaseShopItem item, float y)
        {
            bool equipped = firstCase.EquippedItemId == item.Id;
            var card = DrawItem(item, y, true, 138);
            var apply = kit.Button(Slot(card, "Equip", 91, 38), equipped ? "Стоит на рабочем столе" : "Поставить на стол",
                () => ApplyCaseResult(firstCase.EquipItem(item.Id), $"{item.Name} теперь на рабочем столе."), !equipped);
            apply.interactable = !equipped;
            if (equipped) DrawDeskItem(item.Id, y + 148);
            return y + (equipped ? 244 : 150);
        }

        private RectTransform DrawItem(CaseShopItem item, float y, bool owned, float height)
        {
            var card = Panel(page, item.Id, y, height, Color.white, true);
            var icon = At(card, "ItemArt", 14, 11, 57, 67);
            DrawItemArt(icon, item.Id);
            Write(Slot(card, "Title", 9, 27, 80, 13), item.Name, 16, true, kit.Ink);
            Write(Slot(card, "Details", 35, 33, 80, 13), item.Description, 13, false, BodyText);
            string caption = owned ? "В инвентаре" : item.Price > 0 ? $"{item.Price} игровых монет" : "Подарок партнёра";
            Write(Slot(card, "Price", 67, 18, 80, 13), caption, 12, true, kit.Accent);
            return card;
        }

        private void DrawDeskItem(string itemId, float y)
        {
            var scene = Panel(page, "Desk", y, 86, HeroFill, false);
            var desk = Slot(scene, "DeskTop", 65, 13, 27, 27);
            kit.Box(desk, new Color32(147, 107, 71, 255));
            DrawItemArt(At(scene, "EquippedItem", 32, 4, 65, 62), itemId);
            Write(Slot(scene, "DeskLabel", 22, 35, 108, 16), "Рабочий стол", 16, true, kit.Ink);
        }

        private void DrawItemArt(RectTransform rect, string itemId)
        {
            switch (itemId)
            {
                case "desk_lamp":
                    kit.Box(At(rect, "Shade", 12, 6, 39, 22), Gold);
                    kit.Box(At(rect, "Stem", 29, 23, 5, 27), kit.Ink);
                    kit.Box(At(rect, "Base", 17, 48, 29, 7), kit.Ink);
                    break;
                case "bureau_plant":
                    Disc(At(rect, "LeavesLeft", 10, 8, 24, 25), kit.Accent);
                    Disc(At(rect, "LeavesRight", 27, 3, 23, 28), CityIcons.TintOf(CityLocation.EcoPark));
                    kit.Box(At(rect, "Pot", 16, 31, 29, 25), Gold);
                    break;
                case "partner_mug":
                    Disc(At(rect, "Handle", 39, 20, 16, 19), Gold);
                    Disc(At(rect, "HandleOpening", 42, 24, 9, 11), Color.white);
                    kit.Box(At(rect, "Cup", 11, 15, 34, 37), kit.Accent);
                    IconCenter(At(rect, "CupLogo", 18, 22, 22, 22), "logo_mark", Color.white, 17);
                    break;
                default:
                    Disc(At(rect, "Rim", 12, 5, 35, 35), kit.Ink);
                    Disc(At(rect, "Lens", 17, 10, 25, 25), Pastels[4]);
                    var handle = At(rect, "Handle", 39, 36, 8, 23);
                    handle.localRotation = Quaternion.Euler(0, 0, 40);
                    kit.Box(handle, kit.Ink);
                    break;
            }
        }

        private float DrawCollection()
        {
            Heading("Секретная коллекция");
            int progress = firstCase.PartnerProgress;
            int target = BureauCaseService.PartnerTarget;
            var card = Panel(page, "CollectionSteps", 65, 117, HeroFill, false);
            Say(card, 10, 27, $"{progress} из {target} улик", 18, true, kit.Accent);
            Say(card, 40, 39, "Раскройте две улики в первом деле, чтобы получить подарок кафе.", 14, false, kit.Ink);
            Bar(card, 91, 9, 20, 20, progress / (float)target, kit.Accent);
            CaseShopItem item = BureauCaseService.PartnerItem;
            bool owned = firstCase.OwnsItem(item.Id);
            var gift = DrawItem(item, 196, owned, 138);
            if (owned)
                kit.Button(Slot(gift, "GoToInventory", 91, 38), "К инвентарю", () => OpenBuilding(CityLocation.Bureau));
            else if (progress >= target)
                kit.Button(Slot(gift, "ClaimGift", 91, 38), "Забрать кружку",
                    () => ApplyCaseResult(firstCase.ClaimPartnerItem(), "Кружка в инвентаре бюро."), true);
            else
                kit.Button(Slot(gift, "GoToCase", 91, 38), "К делу", () => Navigate(ScreenView.Tasks));
            kit.Button(Row("BackToShop", 350, 48), "В магазин", () => OpenBuilding(CityLocation.Shop));
            return DrawCaseStatus(414);
        }

        private float DrawPark(float y)
        {
            if (firstCase.Stage == CaseStage.SecondMission)
            {
                kit.Button(Row("FinalMission", y, 52), "Миссия 2 · Разгадать слово", StartStoryPuzzle, true);
                y += 66;
            }
            bool complete = firstCase.ParkChallengeCompletedThisWeek;
            var challenge = Panel(page, "ParkChallenge", y, 128, HeroFill, false);
            Say(challenge, 9, 29, "Недельный челлендж", 19, true, kit.Ink);
            Say(challenge, 42, 23, complete ? "На этой неделе уже пройден" : $"Награда: {BureauCaseService.ParkChallengeCoins} монет",
                14, true, kit.Accent);
            if (!complete)
            {
                int rotation = (int)(firstCase.Today.Date - new DateTime(2024, 1, 1)).TotalDays / 7;
                string weeklyPuzzle = "word_" + (1 + (rotation % 6 + 6) % 6);
                kit.Button(Slot(challenge, "PlayWeekly", 74, 43), "Решить недельный Вордл",
                    () => StartCasePuzzle(CaseMiniGame.Word, weeklyPuzzle, _ => firstCase.CompleteParkChallenge()), true);
            }
            y += 142;
            kit.Button(Row("FreeWord", y, 50), "Играть в бесплатный Вордл", () => StartFreePuzzle(CaseMiniGame.Word));
            kit.Button(Row("Rankings", y + 62, 50), "Рейтинг друзей и городов", () => Navigate(ScreenView.Challenges));
            return y + 124;
        }
    }
}
