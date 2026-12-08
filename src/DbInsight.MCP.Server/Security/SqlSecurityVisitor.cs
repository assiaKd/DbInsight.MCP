using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace DbInsight.MCP.Server.Security;

public sealed class SqlSecurityVisitor : TSqlFragmentVisitor
{
    private readonly List<string> _violations = [];

    public IReadOnlyList<string> Violations =>
        _violations.AsReadOnly();

    public override void ExplicitVisit(SchemaObjectName node)
    {
        if (node.ServerIdentifier is not null)
        {
            _violations.Add(
                "Linked server references are not allowed.");
        }

        if (node.DatabaseIdentifier is not null)
        {
            _violations.Add(
                "Cross-database references are not allowed.");
        }

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(
        NextValueForExpression node)
    {
        _violations.Add(
            "Sequence operations are not allowed.");

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(
        OpenQueryTableReference node)
    {
        _violations.Add(
            "OPENQUERY is not allowed.");

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(
        OpenRowsetTableReference node)
    {
        _violations.Add(
            "OPENROWSET is not allowed.");

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(
        BulkOpenRowset node)
    {
        _violations.Add(
            "OPENROWSET BULK is not allowed.");

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(
        AdHocTableReference node)
    {
        _violations.Add(
            "Ad hoc external data sources are not allowed.");

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(NamedTableReference node)
    {
        if (node.TableHints.Count > 0)
        {
            _violations.Add(
                "Table hints are not allowed.");
        }

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(QualifiedJoin node)
    {
        if (node.JoinHint != JoinHint.None)
        {
            _violations.Add(
                "Join hints are not allowed.");
        }

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(SelectStatement node)
    {
        if (node.Into is not null)
        {
            _violations.Add(
                "SELECT INTO is not allowed.");
        }

        if (node.OptimizerHints.Count > 0)
        {
            _violations.Add(
                "Query hints are not allowed.");
        }

        base.ExplicitVisit(node);
    }
}