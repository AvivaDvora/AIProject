using FluentAssertions;
using FridayHelp.Api.Dtos;
using FridayHelp.Api.Middleware;
using FridayHelp.Api.Models;
using FridayHelp.Api.Repositories;
using FridayHelp.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FridayHelp.Tests;

/// <summary>
/// Covers the five scenarios of the core business rule:
/// (a) valid assignment -> created
/// (b) age not eligible -> 409 AGE_NOT_ELIGIBLE
/// (c) certification expired -> 409 CERTIFICATION_EXPIRED
/// (d) time overlap -> 409 TIME_OVERLAP
/// (e) duplicate assignment to the same slot -> 409
/// In every 409 case the assignments table must be unchanged.
/// </summary>
public class AssignmentServiceTests
{
    private static readonly DateOnly SlotDate = new(2027, 1, 8);

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new AppDbContext(options);
    }

    private sealed record Fixture(AppDbContext Db, AssignmentService Service, int SlotId, int MemberId);

    private static Fixture BuildFixture(
        int memberBirthYear,
        int roleMinAge,
        bool requiresCertification,
        DateOnly? certExpiresOn,
        bool addOverlappingAssignment = false,
        bool addDuplicate = false)
    {
        var db = CreateDb();

        var role = new Role
        {
            Id = 1,
            Name = "תפקיד 1",
            MinAge = roleMinAge,
            MaxAge = null,
            MinPeopleRequired = 2,
            RequiresCertification = requiresCertification,
            CertificationValidMonths = requiresCertification ? 6 : null
        };
        db.Roles.Add(role);

        var member = new HouseholdMember
        {
            Id = 7,
            FullName = "שם מלא 7",
            BirthYear = memberBirthYear,
            MemberType = "child",
            IsActive = true,
            Password = "hash"
        };
        db.HouseholdMembers.Add(member);

        var parent = new HouseholdMember
        {
            Id = 1,
            FullName = "שם מלא 1",
            BirthYear = 1985,
            MemberType = "parent",
            IsActive = true,
            Password = "hash"
        };
        db.HouseholdMembers.Add(parent);

        var slot = new FridaySlot
        {
            Id = 10,
            SlotDate = SlotDate,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(10, 30),
            RoleId = role.Id
        };
        db.FridaySlots.Add(slot);

        if (addOverlappingAssignment)
        {
            var otherSlot = new FridaySlot
            {
                Id = 11,
                SlotDate = SlotDate,
                StartTime = new TimeOnly(10, 0),
                EndTime = new TimeOnly(11, 0),
                RoleId = role.Id
            };
            db.FridaySlots.Add(otherSlot);
            db.Assignments.Add(new Assignment
            {
                Id = 100,
                SlotId = otherSlot.Id,
                MemberId = member.Id,
                AssignedBy = parent.Id,
                CreatedAt = DateTime.UtcNow
            });
        }

        if (addDuplicate)
        {
            db.Assignments.Add(new Assignment
            {
                Id = 101,
                SlotId = slot.Id,
                MemberId = member.Id,
                AssignedBy = parent.Id,
                CreatedAt = DateTime.UtcNow
            });
        }

        if (certExpiresOn.HasValue)
        {
            db.MemberRoles.Add(new MemberRole
            {
                MemberId = member.Id,
                RoleId = role.Id,
                CertifiedOn = certExpiresOn.Value.AddMonths(-6),
                ExpiresOn = certExpiresOn.Value
            });
        }

        db.SaveChanges();

        var service = new AssignmentService(db, new EligibilityService());
        return new Fixture(db, service, slot.Id, member.Id);
    }

    [Fact]
    public async Task Valid_assignment_is_created()
    {
        var f = BuildFixture(memberBirthYear: 2014, roleMinAge: 12, requiresCertification: false, certExpiresOn: null);

        var result = await f.Service.CreateAsync(new AssignmentRequest(f.SlotId, f.MemberId), assignedBy: 1);

        result.Should().NotBeNull();
        result.SlotId.Should().Be(f.SlotId);
        result.MemberId.Should().Be(f.MemberId);
        result.AssignedBy.Should().Be(1);
        (await f.Db.Assignments.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Age_not_eligible_returns_409_and_writes_nothing()
    {
        // birth 2018 -> age 9 at 2027-01-08; role requires 12+
        var f = BuildFixture(memberBirthYear: 2018, roleMinAge: 12, requiresCertification: false, certExpiresOn: null);

        var act = () => f.Service.CreateAsync(new AssignmentRequest(f.SlotId, f.MemberId), assignedBy: 1);

        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(409);
        ex.Which.Code.Should().Be("AGE_NOT_ELIGIBLE");
        ex.Which.Details.Should().NotBeNull();
        (await f.Db.Assignments.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Expired_certification_returns_409_and_writes_nothing()
    {
        var f = BuildFixture(
            memberBirthYear: 2010,
            roleMinAge: 12,
            requiresCertification: true,
            certExpiresOn: SlotDate.AddDays(-1));

        var act = () => f.Service.CreateAsync(new AssignmentRequest(f.SlotId, f.MemberId), assignedBy: 1);

        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(409);
        ex.Which.Code.Should().Be("CERTIFICATION_EXPIRED");
        (await f.Db.Assignments.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Missing_certification_returns_409_and_writes_nothing()
    {
        var f = BuildFixture(memberBirthYear: 2010, roleMinAge: 12, requiresCertification: true, certExpiresOn: null);

        var act = () => f.Service.CreateAsync(new AssignmentRequest(f.SlotId, f.MemberId), assignedBy: 1);

        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(409);
        ex.Which.Code.Should().Be("CERTIFICATION_MISSING");
        (await f.Db.Assignments.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Time_overlap_returns_409_and_writes_nothing()
    {
        var f = BuildFixture(
            memberBirthYear: 2010,
            roleMinAge: 12,
            requiresCertification: false,
            certExpiresOn: null,
            addOverlappingAssignment: true);

        var act = () => f.Service.CreateAsync(new AssignmentRequest(f.SlotId, f.MemberId), assignedBy: 1);

        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(409);
        ex.Which.Code.Should().Be("TIME_OVERLAP");
        // only the pre-existing overlapping assignment remains
        (await f.Db.Assignments.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Duplicate_assignment_returns_409_and_writes_nothing()
    {
        var f = BuildFixture(
            memberBirthYear: 2010,
            roleMinAge: 12,
            requiresCertification: false,
            certExpiresOn: null,
            addDuplicate: true);

        var act = () => f.Service.CreateAsync(new AssignmentRequest(f.SlotId, f.MemberId), assignedBy: 1);

        var ex = await act.Should().ThrowAsync<ApiException>();
        ex.Which.StatusCode.Should().Be(409);
        ex.Which.Code.Should().Be("ALREADY_ASSIGNED");
        (await f.Db.Assignments.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Certification_valid_on_slot_date_is_accepted()
    {
        var f = BuildFixture(
            memberBirthYear: 2010,
            roleMinAge: 12,
            requiresCertification: true,
            certExpiresOn: SlotDate); // expires exactly on the slot date -> still valid

        var result = await f.Service.CreateAsync(new AssignmentRequest(f.SlotId, f.MemberId), assignedBy: 1);

        result.Should().NotBeNull();
        (await f.Db.Assignments.CountAsync()).Should().Be(1);
    }
}
