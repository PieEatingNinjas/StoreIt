using Bogus;
using StoreIt.Core.Models;

namespace StoreIt.Core.Tests.Support;

internal sealed class CardFaker : Faker<CustomerCard>
{
    public CardFaker()
    {
        UseSeed(42);
        RuleFor(card => card.Id, faker => faker.Random.Int(1, 10000));
        RuleFor(card => card.Name, faker => faker.Company.CompanyName());
        RuleFor(card => card.Description, faker => faker.Lorem.Sentence());
        RuleFor(card => card.CustomCode, faker => faker.Random.Replace("MEM-########"));
        RuleFor(card => card.Color, "#2196F3");
    }
}
