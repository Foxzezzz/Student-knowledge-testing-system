using KnowledgeTesting.Api.Data;

namespace KnowledgeTesting.Api.Services;

public static class SeedTests
{
    public static List<TestEntity> Create()
    {
        return new List<TestEntity>
        {
            Build("Основы C#", "Типы данных, классы и базовые операторы языка", new[]
            {
                Q("Что такое C#?", 0, "Язык программирования", "Система управления базами данных", "Операционная система"),
                Q("Какой тип хранит целые числа в C#?", 1, "string", "int", "bool"),
                Q("Какое ключевое слово объявляет класс?", 0, "class", "return", "using"),
                Q("Какое значение относится к типу bool?", 1, "3.14", "true", "текст"),
                Q("Что делает оператор return?", 1, "Объявляет переменную", "Возвращает управление и при необходимости значение", "Создаёт файл"),
                Q("Чем string отличается от char?", 2, "Ничем", "string хранит только цифры", "string хранит последовательность символов, char один символ")
            }),
            Build("Коллекции и LINQ", "Списки, словари и запросы к последовательностям", new[]
            {
                Q("Какая коллекция хранит пары ключ и значение?", 2, "List<T>", "Queue<T>", "Dictionary<TKey, TValue>"),
                Q("Какой метод LINQ отбирает элементы по условию?", 0, "Where", "Select", "OrderBy"),
                Q("Что вернёт метод Count() для пустого списка?", 1, "null", "0", "-1"),
                Q("Какой метод LINQ преобразует каждый элемент последовательности?", 1, "Where", "Select", "First"),
                Q("Что произойдёт при First() на пустой последовательности?", 2, "Вернётся null", "Вернётся 0", "Будет выброшено исключение InvalidOperationException"),
                Q("Какая коллекция работает по принципу первым пришёл, первым ушёл?", 0, "Queue<T>", "Stack<T>", "HashSet<T>")
            }),
            Build("Работа с базами данных", "SQL, первичные ключи и Entity Framework Core", new[]
            {
                Q("Какая команда SQL выбирает данные из таблицы?", 0, "SELECT", "INSERT", "DELETE"),
                Q("Для чего нужен первичный ключ?", 1, "Для шифрования данных", "Для однозначной идентификации строки таблицы", "Для сортировки по алфавиту"),
                Q("Какой метод Entity Framework Core сохраняет изменения в базе?", 2, "Commit", "Flush", "SaveChanges"),
                Q("Что обеспечивает внешний ключ?", 0, "Связь между таблицами", "Скорость запросов", "Резервное копирование"),
                Q("Какая команда SQL удаляет строки?", 2, "DROP", "REMOVE", "DELETE"),
                Q("Что делает индекс в базе данных?", 1, "Хранит копии таблицы", "Ускоряет поиск по столбцу", "Запрещает изменение данных")
            })
        };
    }

    private static TestEntity Build(string title, string description, IEnumerable<QuestionEntity> questions)
    {
        var test = new TestEntity { Title = title, Description = description };
        var position = 1;
        foreach (var question in questions)
        {
            question.Position = position++;
            test.Questions.Add(question);
        }
        return test;
    }

    private static QuestionEntity Q(string text, int correct, params string[] options)
    {
        return new QuestionEntity { Text = text, Options = options, CorrectOptionIndex = correct };
    }
}
