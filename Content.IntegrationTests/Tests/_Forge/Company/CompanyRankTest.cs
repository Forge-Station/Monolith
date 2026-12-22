#nullable enable
using System.Linq;
using System.Threading.Tasks;
using Content.Server._Forge.Company;
using Content.Server._Mono.Company;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared.Roles;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Company;

[TestFixture]
[TestOf(typeof(CompanyRankSystem))]
public sealed class CompanyRankTest
{
    private static readonly ProtoId<JobPrototype> Recruit = "TsfRecruit";
    private static readonly ProtoId<JobPrototype> SquadLeader = "TsfSl";
    private static readonly ProtoId<JobPrototype> Commander = "TsfCommandingOfficer";

    [Test]
    public async Task PrototypesTest()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;

        await server.WaitAssertion(() =>
        {
            var prototypes = server.ResolveDependency<IPrototypeManager>();
            var loc = server.ResolveDependency<ILocalizationManager>();
            var ranks = prototypes.EnumeratePrototypes<CompanyRankPrototype>().ToList();

            Assert.Multiple(() =>
            {
                Assert.That(ranks.Select(r => CompanyRanks.RoleId(r.ID)), Is.Unique);
                foreach (var rank in ranks)
                {
                    Assert.That(prototypes.HasIndex(rank.Company), rank.ID);
                    foreach (var job in rank.Jobs)
                        Assert.That(prototypes.HasIndex(job), $"{rank.ID}: {job}");

                    Assert.That(rank.Jobs, Does.Contain(rank.Job), $"{rank.ID}: the main job is not among its jobs");

                    if (!rank.Entry)
                        Assert.That(loc.HasString(rank.Name), $"{rank.ID}: no locale for {rank.Name}");
                }
            });
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task GrantTest()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var company = server.ResolveDependency<CompanyManager>();
        var system = server.ResolveDependency<IEntityManager>().System<CompanyRankSystem>();
        var user = pair.Player!.UserId;
        var sergeant = CompanyRanks.RoleId("TsfRankSergeant");
        var slot = 0;
        var name = string.Empty;

        await server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                Assert.That(company.MaxMembers("TSF"), Is.EqualTo(100));
                Assert.That(company.MaxMembers("Imperial"), Is.EqualTo(100));
                Assert.That(company.MaxMembers("DarkMatterEnterprises"), Is.EqualTo(CompanyOrgLimits.MaxMembersPerCompany));
                Assert.That(company.GetRoleDatas("TSF").Select(r => r.RoleId), Does.Contain(sergeant));
                Assert.That(system.IsAllowed(user, Recruit), "A newcomer must be able to take the entry job.");
                Assert.That(system.IsAllowed(user, SquadLeader), Is.False);
            });
            Assert.That(company.TryGetCharacterContext(user, out slot, out name));
        });

        Task<bool> add = default!;
        await server.WaitPost(() => add = company.AddMember(user, "TSF", slot, name));
        await Finish(pair, add);

        await server.WaitAssertion(() =>
        {
            Assert.That(system.IsAllowed(user, Recruit));
            Assert.That(system.IsAllowed(user, SquadLeader), Is.False);
        });

        Task<bool> assign = default!;
        await server.WaitPost(() => assign = company.AssignRole("TSF", user, sergeant, characterSlot: slot));
        await Finish(pair, assign);

        await server.WaitAssertion(() =>
        {
            Assert.That(system.IsAllowed(user, SquadLeader));
            Assert.That(system.IsAllowed(user, Commander), Is.False);
        });

        Task remove = default!;
        await server.WaitPost(() => remove = company.RemoveCharacter(user, slot));
        await Finish(pair, remove);

        await server.WaitAssertion(() =>
        {
            Assert.That(company.GetMemberForCharacter(user, slot), Is.Null, "A deleted character stayed in the company.");
            Assert.That(system.IsAllowed(user, SquadLeader), Is.False);
        });

        await pair.CleanReturnAsync();
    }

    private static async Task Finish(Pair.TestPair pair, Task task)
    {
        for (var i = 0; i < 300 && !task.IsCompleted; i++)
            await pair.RunTicksSync(1);

        Assert.That(task.IsCompleted, "Database call did not finish.");
        await task;
    }
}
