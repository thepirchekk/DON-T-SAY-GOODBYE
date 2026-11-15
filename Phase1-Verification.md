# Проверка этапа 1

15 ноября 2026. Исходное состояние проекта сохранено в Git, коммит `11c1d2d`.

| Проверка | Ожидание | Факт |
| --- | --- | --- |
| Импорт проекта в Unity 6000.3.7f1 | Unity импортирует сцены Bootstrap и Seance и разрешает зависимости | Импорт в отдельной копии завершился с кодом 0. Unity записала версии в `Packages/packages-lock.json`. |
| Запуск сцен в Unity 6000.3.7f1 Editor | Bootstrap загружает Seance. В Seance один OVRCameraRig, слой passthrough и тестовый куб | Переход и наличие объектов подтверждены в Play Mode. Работа passthrough проверяется на устройстве. |
| Android APK ARM64 IL2CPP | Unity собирает APK | `Build/DontSayGoodbye-Phase1.apk` собран как Development Build. Проверены подпись APK v2, `arm64-v8a`, библиотеки IL2CPP и OpenXR, VR-категория и passthrough в манифесте. |
| Первый запуск на Quest 3 | Видны passthrough и тестовый куб, системное меню открывается | Устройство пока недоступно. |
| Закрытие и повторный запуск на Quest 3 | Сеанс снова запускается, в логах нет ошибок приложения | Устройство пока недоступно. |

Версии в проекте: Unity 6000.3.7f1, URP 17.3.0, Unity OpenXR 1.19.0, Meta XR Core, Interaction SDK и MR Utility Kit 209.0.0. Совместимость на Quest 3 предстоит подтвердить.

Сборка `com.dontsaygoodbye.quest` версии 0.1.0 использует Vulkan, минимальный Android API 32 и целевой API 34. Инструменты сборки: OpenJDK 17.0.9, NDK r27c, Android Build Tools 36.0.0.

После сбоя установщика исходная папка SDK сохранена как `AndroidSDK.before-hub-retry` рядом с `AndroidPlayer`. Android Build Support, SDK, NDK и OpenJDK установлены повторно.

Аппаратная приёмка этапа 1 остаётся открытой. Пользователь разрешил начать прототипирование этапа 2 в Unity Editor до получения Quest 3.
