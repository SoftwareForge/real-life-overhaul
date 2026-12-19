using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using RealLifeOverhaul;
using RealLifeOverhaul.Planner;

internal static partial class Program
{
    // The Planner's pace by car or taxi is the game's own rule, read from its code on disk: a taxi ride and a car sent over the
    // bridge take MinutePerMeter game minutes a metre of straight line, times the game-speed option; a private driver takes
    // GetTimeMultiplier of it. PlannerRules says the same in hundredths of a metre of street (Planner/PlannerRules.cs).
    private static void PlannerPaces(GameFiles files)
    {
        Section("planner paces: the game's taxi rule against PlannerRules");
        FoundType taxi = files.Find("BigAmbitions", "TaxiSystem");
        FoundType bridge = files.Find("BigAmbitions", "Vehicles.SkipBridgeHelper");
        FoundType driver = files.Find("BigAmbitions", "Helpers.PrivateDriverVehicle");
        Check(taxi.Exists && bridge.Exists && driver.Exists, "planner paces: TaxiSystem, Vehicles.SkipBridgeHelper and Helpers.PrivateDriverVehicle exist");
        if (!taxi.Exists || !bridge.Exists || !driver.Exists)
        {
            return;
        }
        float taxiRate = ConstSingle(taxi, "MinutePerMeter"), bridgeRate = ConstSingle(bridge, "MinutePerMeter");
        double planner = PlannerRules.StreetFactor / (double)PlannerRules.DrivePerMinute;   // game minutes a metre of straight line
        Check(taxiRate > 0f && Math.Abs(planner - taxiRate) < 1e-6,
            "planner paces: StreetFactor / DrivePerMinute (" + planner.ToString("0.#####") + ") is the taxi's MinutePerMeter (" + taxiRate.ToString("0.#####") + ")");
        Check(bridgeRate == taxiRate, "planner paces: a car over the bridge takes the taxi's minutes a metre (" + bridgeRate.ToString("0.#####") + ")");

        float ride = LiteralReturned(driver, "GetTimeMultiplier");
        Check(Math.Abs(ride - PlannerRules.PrivateDriverRide / 100f) < 1e-6,
            "planner paces: a private driver's ride is PrivateDriverRide per cent of a taxi's (" + ride.ToString("0.###") + ")");

        Check(Calls(taxi, "GetTravelDurationMinutes", "PlayerPrefSettings", "get_GameSpeed") && AnyCalls(bridge, "PlayerPrefSettings", "get_GameSpeed"),
            "planner paces: the game multiplies the ride's minutes by the game-speed option, which PlannerGame scales the paces by");
        Check(files.Find("BigAmbitions", "GameInstance").Exists && HasField(files.Find("BigAmbitions", "GameInstance"), "activePrivateDriverContract"),
            "planner paces: GameInstance.activePrivateDriverContract, the key PlannerGame reads for a private driver, exists");
    }

    // a const float field's value; NaN if missing
    private static float ConstSingle(FoundType t, string field)
    {
        MetadataReader md = t.Assembly.Md;
        foreach (FieldDefinitionHandle h in t.Def.GetFields())
        {
            FieldDefinition f = md.GetFieldDefinition(h);
            if (md.GetString(f.Name) != field || f.GetDefaultValue().IsNil)
            {
                continue;
            }
            Constant c = md.GetConstant(f.GetDefaultValue());
            return c.TypeCode == ConstantTypeCode.Single ? md.GetBlobReader(c.Value).ReadSingle() : float.NaN;
        }
        return float.NaN;
    }

    private static bool HasField(FoundType t, string field)
    {
        MetadataReader md = t.Assembly.Md;
        return t.Exists && t.Def.GetFields().Any(h => md.GetString(md.GetFieldDefinition(h).Name) == field);
    }

    private static byte[] BodyOf(FoundType t, string method)
    {
        MetadataReader md = t.Assembly.Md;
        foreach (MethodDefinitionHandle h in t.Def.GetMethods())
        {
            MethodDefinition m = md.GetMethodDefinition(h);
            if (md.GetString(m.Name) == method && m.RelativeVirtualAddress != 0)
            {
                return t.Assembly.Pe.GetMethodBody(m.RelativeVirtualAddress).GetILBytes();
            }
        }
        return null;
    }

    // the float a method returns when its body is one ldc.r4 and its ret; NaN for any other body
    private static float LiteralReturned(FoundType t, string method)
    {
        byte[] il = BodyOf(t, method);
        if (il == null)
        {
            return float.NaN;
        }
        var steps = Steps(il).Where(s => s.Op != 0x00).ToList();   // nops of a debug build left out
        return steps.Count == 2 && steps[0].Op == 0x22 && steps[1].Op == 0x2A ? BitConverter.ToSingle(il, steps[0].Offset + 1) : float.NaN;
    }

    private static bool Calls(FoundType t, string method, string type, string callee)
    {
        byte[] il = BodyOf(t, method);
        return il != null && CallsIn(t.Assembly.Md, il, type, callee);
    }

    // in any method of the type or of a type nested in it (a coroutine's body is a class of its own)
    private static bool AnyCalls(FoundType t, string type, string callee)
    {
        return AnyCallsIn(t.Assembly, t.Def, type, callee);
    }

    private static bool AnyCallsIn(GameAssembly a, TypeDefinition def, string type, string callee)
    {
        MetadataReader md = a.Md;
        foreach (MethodDefinitionHandle h in def.GetMethods())
        {
            MethodDefinition m = md.GetMethodDefinition(h);
            if (m.RelativeVirtualAddress != 0 && CallsIn(md, a.Pe.GetMethodBody(m.RelativeVirtualAddress).GetILBytes(), type, callee))
            {
                return true;
            }
        }
        foreach (TypeDefinitionHandle nested in def.GetNestedTypes())
        {
            if (AnyCallsIn(a, md.GetTypeDefinition(nested), type, callee))
            {
                return true;
            }
        }
        return false;
    }

    // a call to a method of this assembly by its type's and its own name
    private static bool CallsIn(MetadataReader md, byte[] il, string type, string callee)
    {
        foreach (var s in Steps(il))
        {
            if (s.Op != 0x28 || (s.Operand >> 24) != 0x06)
            {
                continue;
            }
            MethodDefinition m = md.GetMethodDefinition(MetadataTokens.MethodDefinitionHandle(s.Operand & 0xFFFFFF));
            if (md.GetString(m.Name) == callee && md.GetString(md.GetTypeDefinition(m.GetDeclaringType()).Name) == type)
            {
                return true;
            }
        }
        return false;
    }
}
