// This file is used by Code Analysis to maintain SuppressMessage
// attributes that are applied to this project.
// Project-level suppressions either have no target or are given
// a specific target and scoped to a namespace, type, member, etc.

using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Globalization", "CA1311:Specify a culture or use an invariant version", Justification = "<Pending>", Scope = "member", Target = "~M:GameStore.Engine.Engine.QueryPipeline.GameFilteringStep.ApplyNameFilter(System.Linq.IQueryable{GameStore.Repository.Entities.Game},System.String)~System.Linq.IQueryable{GameStore.Repository.Entities.Game}")]
[assembly: SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1404:Code analysis suppression should have justification", Justification = "<Pending>")]
[assembly: SuppressMessage("Style", "IDE0045:Convert to conditional expression", Justification = "<Pending>", Scope = "member", Target = "~M:GameStore.Engine.Engine.MongoGameReadService.GetGamesAsync(GameStore.Engine.DTO.GameFilterRequest,System.Threading.CancellationToken)~System.Threading.Tasks.Task{GameStore.Engine.DTO.PagedGamesResponse}")]
[assembly: SuppressMessage("Style", "IDE0046:Convert to conditional expression", Justification = "<Pending>", Scope = "member", Target = "~M:GameStore.Engine.Engine.MongoGameReadService.ParsePageSize(System.String)~System.Nullable{System.Int32}")]
[assembly: SuppressMessage("Style", "IDE0046:Convert to conditional expression", Justification = "<Pending>", Scope = "member", Target = "~M:GameStore.Engine.Engine.MongoGameReadService.CalculateTotalPages(System.Int32,System.Nullable{System.Int32})~System.Int32")]
