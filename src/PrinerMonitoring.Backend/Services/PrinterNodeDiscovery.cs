using Opc.Ua;
using Opc.Ua.Client;
using PrinterMonitoring.Backend.Models;

namespace PrinterMonitoring.Backend.Services;

public class PrinterNodeDiscovery
{
    public async Task<PrinterNodeIds> DiscoverAsync(ManagedSession session, CancellationToken cT)
    {
        var browser = new Browser(session)
        {
            BrowseDirection = BrowseDirection.Forward,
            ReferenceTypeId = ReferenceTypeIds.HierarchicalReferences,
            IncludeSubtypes = true,
            NodeClassMask = (uint)(NodeClass.Object | NodeClass.Variable | NodeClass.Method),
        };

        NodeId printer = await FindChildAsync(
            browser,
            ObjectIds.ObjectsFolder,
            "Printer",
            session,
            cT
        );

        NodeId identification = await FindChildAsync(
            browser,
            printer,
            "Identification",
            session,
            cT
        );

        NodeId status = await FindChildAsync(browser, printer, "Status", session, cT);

        NodeId production = await FindChildAsync(browser, printer, "Production", session, cT);

        NodeId sensors = await FindChildAsync(browser, printer, "Sensors", session, cT);

        return new PrinterNodeIds(
            Printer: printer,
            Start: await FindChildAsync(browser, printer, "Start", session, cT),
            Pause: await FindChildAsync(browser, printer, "Pause", session, cT),
            Resume: await FindChildAsync(browser, printer, "Resume", session, cT),
            Stop: await FindChildAsync(browser, printer, "Stop", session, cT),
            Reset: await FindChildAsync(browser, printer, "Reset", session, cT),
            PrinterId: await FindChildAsync(browser, identification, "PrinterId", session, cT),
            Manufacturer: await FindChildAsync(
                browser,
                identification,
                "Manufacturer",
                session,
                cT
            ),
            Model: await FindChildAsync(browser, identification, "Model", session, cT),
            State: await FindChildAsync(browser, status, "State", session, cT),
            IsOnline: await FindChildAsync(browser, status, "IsOnline", session, cT),
            HasError: await FindChildAsync(browser, status, "HasError", session, cT),
            ErrorMessage: await FindChildAsync(browser, status, "ErrorMessage", session, cT),
            CurrentJob: await FindChildAsync(browser, production, "CurrentJob", session, cT),
            Progress: await FindChildAsync(browser, production, "Progress", session, cT),
            PrintedItems: await FindChildAsync(browser, production, "PrintedItems", session, cT),
            TargetItems: await FindChildAsync(browser, production, "TargetItems", session, cT),
            Temperature: await FindChildAsync(browser, sensors, "Temperature", session, cT),
            PaperLevel: await FindChildAsync(browser, sensors, "PaperLevel", session, cT),
            InkLevel: await FindChildAsync(browser, sensors, "InkLevel", session, cT)
        );
    }

    private static async Task<NodeId> FindChildAsync(
        Browser browser,
        NodeId parentId,
        string childName,
        ManagedSession session,
        CancellationToken cancellationToken
    )
    {
        var children = await browser.BrowseAsync(parentId, cancellationToken);

        var child = children.Find(reference =>
            string.Equals(reference.DisplayName.Text, childName, StringComparison.Ordinal)
        );

        if (child == null)
        {
            throw new InvalidOperationException(
                $"Could not find node '{childName}' under '{parentId}'."
            );
        }

        if (ExpandedNodeId.ToNodeId(child.NodeId, session.NamespaceUris) == null)
        {
            throw new InvalidOperationException($"Could not resolve NodeId for '{childName}'.");
        }
        return ExpandedNodeId.ToNodeId(child.NodeId, session.NamespaceUris);
    }
}
