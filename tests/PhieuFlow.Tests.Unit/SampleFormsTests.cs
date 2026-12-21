using System.Text.Json.Serialization;
using AwesomeAssertions;
using PhieuFlow.Demo;
using PhieuFlow.Hub.Contracts.Forms;
using PhieuFlow.Hub.Contracts.Validation;
using Xunit;

namespace PhieuFlow.Tests.Unit;

/// <summary>The demo's sample data obeys the rules that real forms obey.</summary>
public sealed class SampleFormsTests
{
    private static readonly List<SampleForm> Samples = SampleForms.Create(DateTimeOffset.UtcNow);

    [Fact]
    public void TestCreate_When_FormIsPublished_Should_PassThePublishRules()
    {
        Samples.Where(s => s.Form.Status == FormVersionStatusDto.Published)
            .Should().OnlyContain(s => new FormPublishValidator().Validate(s.Form));
    }

    [Fact]
    public void TestCreate_When_Called_Should_CoverEveryQuestionType()
    {
        var allTypes = typeof(QuestionDto).GetCustomAttributes(typeof(JsonDerivedTypeAttribute), false)
            .Cast<JsonDerivedTypeAttribute>().Select(a => a.DerivedType);

        Samples.SelectMany(s => s.Form.Pages).SelectMany(p => p.Questions).Select(q => q.GetType()).Distinct()
            .Should().BeEquivalentTo(allTypes);
    }

    [Fact]
    public void TestCreate_With_Responses_Should_AnswerEveryQuestion()
    {
        foreach (var sample in Samples)
        {
            var questionIds = sample.Form.Pages.SelectMany(p => p.Questions).Select(q => q.Id).ToList();
            sample.Submissions.Should().OnlyContain(
                s => s.Answers.Select(a => a.QuestionId).SequenceEqual(questionIds));
        }
    }
}
