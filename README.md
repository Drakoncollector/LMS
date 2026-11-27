# LMS - учебная платформа

WPF-приложение (.NET 9, MVVM) для управления курсами, модулями, уроками,
заданиями и прогрессом студентов. Вариант 5 курсовой работы.

## Запуск

    dotnet run --project LmsApp

Требуется Windows + .NET 9 SDK.

## Хранение данных

Каталог Data рядом с исполняемым файлом (AppContext.BaseDirectory/Data):

- courses.json - курсы с модулями и уроками
- students.json - студенты
- enrollments.json - записи на курсы
- submissions.json - сдачи заданий

При первом запуске создаётся демо-набор.

## Реализованные требования

- Каталог курсов; TreeView + HierarchicalDataTemplate (курс -> модуль -> урок)
- ViewModel-first навигация: ContentControl + DataTemplate
- Задания с ICollectionView (фильтр и сортировка по сроку)
- Прогресс: % уроков и средний балл (вычисляемые свойства + ProgressBar)
- IValueConverter: прогресс, срок сдачи, статус
- IDataErrorInfo: обязательные поля, балл не больше максимума
- Асинхронная публикация с IsBusy, отменой и защитой от повторного запуска
- System.Text.Json, async/await, устойчивость к повреждённым файлам
- MVVM без сторонних фреймворков
