using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Shared.Search;

/// <summary>
/// Approximate (substring) search helpers for SQL Server with Vietnamese CI_AI collation.
/// </summary>
public static class ApproximateSearch
{
    public const string VietnameseCiAi = "Vietnamese_CI_AI";

    public static string? Normalize(string? q) =>
        string.IsNullOrWhiteSpace(q) ? null : q.Trim();

    public static string LikePattern(string q) => $"%{EscapeLike(q)}%";

    public static string EscapeLike(string value) =>
        value.Replace("[", "[[]", StringComparison.Ordinal)
            .Replace("%", "[%]", StringComparison.Ordinal)
            .Replace("_", "[_]", StringComparison.Ordinal);

    /// <summary>
    /// Filters where any of the given string columns matches <paramref name="q"/>
    /// using Vietnamese accent-insensitive, case-insensitive LIKE.
    /// </summary>
    public static IQueryable<T> WhereApproximate<T>(
        this IQueryable<T> source,
        string? q,
        params Expression<Func<T, string?>>[] fields)
    {
        var search = Normalize(q);
        if (search is null || fields.Length == 0) return source;

        var pattern = LikePattern(search);
        var parameter = Expression.Parameter(typeof(T), "e");
        Expression? combined = null;

        var collate = typeof(RelationalDbFunctionsExtensions).GetMethods()
            .First(m => m.Name == nameof(RelationalDbFunctionsExtensions.Collate)
                        && m.IsGenericMethod
                        && m.GetParameters().Length == 3);
        collate = collate.MakeGenericMethod(typeof(string));

        var like = typeof(DbFunctionsExtensions).GetMethods()
            .First(m => m.Name == nameof(DbFunctionsExtensions.Like)
                        && m.GetParameters().Length == 3
                        && m.GetParameters()[1].ParameterType == typeof(string));

        var efFunctions = Expression.Property(null, typeof(EF), nameof(EF.Functions));

        foreach (var field in fields)
        {
            var body = new ReplaceParameterVisitor(field.Parameters[0], parameter).Visit(field.Body)!;
            var coalesced = Expression.Coalesce(body, Expression.Constant(string.Empty));
            var collated = Expression.Call(
                collate,
                efFunctions,
                coalesced,
                Expression.Constant(VietnameseCiAi));
            var likeCall = Expression.Call(
                like,
                efFunctions,
                collated,
                Expression.Constant(pattern));

            combined = combined is null ? likeCall : Expression.OrElse(combined, likeCall);
        }

        var lambda = Expression.Lambda<Func<T, bool>>(combined!, parameter);
        return source.Where(lambda);
    }

    /// <summary>Convenience for common collated LIKE check inside repository LINQ.</summary>
    public static bool LikeCiAi(string? value, string pattern) =>
        EF.Functions.Like(EF.Functions.Collate(value ?? string.Empty, VietnameseCiAi), pattern);

    private sealed class ReplaceParameterVisitor(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) =>
            node == from ? to : base.VisitParameter(node);
    }
}
