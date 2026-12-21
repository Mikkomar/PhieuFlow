using PhieuFlow.Hub.Contracts.Forms;
using PhieuFlow.Hub.Contracts.Submissions;

namespace PhieuFlow.Demo;

/// <summary>
/// The forms that both UIs show in demo mode. Ids are fixed, so a link to a sample form
/// still works after a restart.
/// </summary>
public static class SampleForms
{
    /// <summary>Builds a new object tree on every call. The caller owns it and can change it.</summary>
    public static List<SampleForm> Create(DateTimeOffset now) =>
        [Onboarding(now), Satisfaction(now), Workshop(now), Compliance(now)];

    private static SampleForm Onboarding(DateTimeOffset now)
    {
        var id = new IdSequence(1);
        return Published(id, now.AddDays(-12), "Employee onboarding checklist",
            "Filled in by every new hire during their first week. Takes about ten minutes.",
            [
                Page(id, "Personal details",
                    TextArea(id, "Full name as it appears on your contract", required: true, min: 2, max: 120),
                    new DropDownQuestionDto
                    {
                        Id = id.Next(), Text = "Which department are you joining?", IsRequired = true,
                        Options = Options(id, "Operations", "Finance", "Engineering"),
                    },
                    new RadioButtonQuestionDto
                    {
                        Id = id.Next(), Text = "Contract type", IsRequired = true,
                        Options = Options(id, "Permanent", "Fixed term", "Contractor"),
                    },
                    new CheckboxQuestionDto
                    {
                        Id = id.Next(), Text = "Signed contract", IsRequired = false,
                        Label = "I have returned my signed contract",
                    }),
                Page(id, "Equipment",
                    new CheckBoxGroupQuestionDto
                    {
                        Id = id.Next(), Text = "What equipment do you need?", IsRequired = true,
                        Options = Options(id, "Laptop", "Monitor", "Headset", "Phone"),
                        MinSelections = 1, MaxSelections = 3,
                    },
                    new CalendarQuestionDto
                    {
                        Id = id.Next(), Text = "When do you need it?", IsRequired = false,
                    }),
            ],
            ["Aino Example", "Engineering", "Permanent", "Yes", "Laptop, Monitor", null],
            ["Sam Sample", "Finance", "Fixed term", "No", "Laptop, Headset", null]);
    }

    private static SampleForm Satisfaction(DateTimeOffset now)
    {
        var id = new IdSequence(2);
        return Published(id, now.AddDays(-5), "Customer satisfaction survey",
            "Tell us how your latest order went.",
            [
                Page(id, "Feedback",
                    new NumberQuestionDto
                    {
                        Id = id.Next(), Text = "How likely are you to recommend us, from 0 to 10?",
                        IsRequired = true, Min = 0, Max = 10,
                    },
                    new RadioButtonQuestionDto
                    {
                        Id = id.Next(), Text = "How was the delivery?", IsRequired = true,
                        Options = Options(id, "Faster than expected", "As expected", "Too slow"),
                    },
                    TextArea(id, "What could we do better?", required: false, min: null, max: 500)),
            ],
            ["9", "As expected", "Nothing comes to mind."],
            ["6", "Too slow", "Send a message when the parcel is late."],
            ["10", "Faster than expected", null]);
    }

    private static SampleForm Workshop(DateTimeOffset now)
    {
        var id = new IdSequence(3);
        return Published(id, now.AddDays(-2), "Workshop sign-up",
            "Reserve a place in the next workshop.",
            [
                Page(id, "Sign up",
                    TextArea(id, "Your name", required: true, min: 2, max: 120),
                    new DropDownQuestionDto
                    {
                        Id = id.Next(), Text = "Which session suits you?", IsRequired = true,
                        Options = Options(id, "Morning", "Afternoon"),
                    }),
            ]);
    }

    private static SampleForm Compliance(DateTimeOffset now)
    {
        var id = new IdSequence(4);
        var form = Form(id, now.AddDays(-1), FormVersionStatusDto.Draft,
            "Supplier compliance declaration", "A draft that is not open for responses yet.",
            [
                Page(id, "Declaration",
                    TextArea(id, "Company name", required: true, min: 2, max: 200),
                    new CheckboxQuestionDto
                    {
                        Id = id.Next(), Text = "Code of conduct", IsRequired = true,
                        Label = "We accept the supplier code of conduct",
                    }),
            ]);
        return new SampleForm(form, PublishedAt: null, Submissions: []);
    }

    // Each entry in responses has one display value per question, in form order.
    private static SampleForm Published(
        IdSequence id, DateTimeOffset at, string title, string description,
        List<FormPageDto> pages, params string?[][] responses)
    {
        var form = Form(id, at, FormVersionStatusDto.Published, title, description, pages);
        form.LatestPublishedVersionNumber = form.VersionNumber;

        var questions = pages.SelectMany(p => p.Questions).ToList();
        var submissions = responses.Select((values, index) => new SubmissionListItemDto
        {
            Id = id.Next(),
            SubmittedAt = at.AddHours(5 * (index + 1)),
            FormVersionNumber = form.VersionNumber,
            Answers = questions.Zip(values, (question, value) => (question, value))
                .Select((pair, order) => new SubmissionAnswerValueDto
                {
                    QuestionId = pair.question.Id,
                    QuestionText = pair.question.Text,
                    Order = order,
                    Value = pair.value,
                }).ToList(),
        }).ToList();

        return new SampleForm(form, at, submissions);
    }

    private static FormDto Form(
        IdSequence id, DateTimeOffset at, FormVersionStatusDto status,
        string title, string description, List<FormPageDto> pages) => new()
    {
        Id = id.FormId,
        Title = title,
        Description = description,
        CreatedAt = at,
        LastModifiedAt = at,
        Revision = 1,
        VersionNumber = 1,
        Status = status,
        Pages = pages,
    };

    private static FormPageDto Page(IdSequence id, string title, params QuestionDto[] questions) =>
        new() { Id = id.Next(), Title = title, Questions = [.. questions] };

    private static TextAreaQuestionDto TextArea(IdSequence id, string text, bool required, int? min, int? max) =>
        new() { Id = id.Next(), Text = text, IsRequired = required, MinLength = min, MaxLength = max };

    private static List<QuestionOptionDto> Options(IdSequence id, params string[] labels) =>
        labels.Select((label, order) => new QuestionOptionDto { Id = id.Next(), Label = label, Order = order }).ToList();

    // Deterministic ids: the first group is the form, the last group counts its nodes.
    private sealed class IdSequence(int form)
    {
        private int _node;

        public Guid FormId { get; } = Build(form, 0);

        public Guid Next() => Build(form, ++_node);

        private static Guid Build(int form, int node) => Guid.Parse($"{form:x8}-0000-4000-8000-{node:x12}");
    }
}
