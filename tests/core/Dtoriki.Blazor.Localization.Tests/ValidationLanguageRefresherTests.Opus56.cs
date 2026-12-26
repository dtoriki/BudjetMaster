/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс ValidationLanguageRefresher.
 *
 * Тесты покрывают следующие аспекты:
 * 1. При смене языка заново проверяются только поля с ошибкой.
 * 2. Без формы компонент сообщает об ошибке размещения.
 */

using Dtoriki.Blazor.Localization.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Dtoriki.Blazor.Localization.Tests;

public partial class ValidationLanguageRefresherTests
{
    private sealed class FormModel
    {
        public string Invalid { get; set; }

        public string Untouched { get; set; }
    }

    /*
     * Этот тест проверяет, что после смены языка форма перепроверяет поле с ошибкой и не трогает остальные.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task LanguageChange_RevalidatesOnlyInvalidFields()
    {
        // Arrange
        EditContext editContext = new(new FormModel());
        ValidationMessageStore messages = new(editContext);
        messages.Add(editContext.Field(nameof(FormModel.Invalid)), "ошибка");
        List<string> validated = [];
        editContext.OnFieldChanged += (_, args) => validated.Add(args.FieldIdentifier.FieldName);
        await using LanguagePage page = await LanguagePage.OpenAsync(CreateForm(editContext));

        // Act
        await page.ChangeLanguageAsync("en");

        // Assert
        Assert.Equal([nameof(FormModel.Invalid)], validated);
    }

    /*
     * Этот тест проверяет, что компонент нельзя разместить вне формы.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task Render_Throws_WhenFormIsMissing()
    {
        // Arrange
        RenderFragment content = builder =>
        {
            builder.OpenComponent<ValidationLanguageRefresher>(0);
            builder.CloseComponent();
        };

        // Act
        Task Render() => LanguagePage.OpenAsync(content);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(Render);
    }

    private static RenderFragment CreateForm(EditContext editContext)
    {
        return builder =>
        {
            builder.OpenComponent<CascadingValue<EditContext>>(0);
            builder.AddComponentParameter(1, nameof(CascadingValue<EditContext>.Value), editContext);
            builder.AddComponentParameter(2, nameof(CascadingValue<EditContext>.ChildContent), (RenderFragment)(form =>
            {
                form.OpenComponent<ValidationLanguageRefresher>(0);
                form.CloseComponent();
            }));
            builder.CloseComponent();
        };
    }
}
