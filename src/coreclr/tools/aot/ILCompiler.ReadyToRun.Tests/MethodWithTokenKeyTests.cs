// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

extern alias crossgen2;

using crossgen2::ILCompiler.DependencyAnalysis.ReadyToRun;
using crossgen2::Internal.JitInterface;
using NodeFactory = crossgen2::ILCompiler.DependencyAnalysis.NodeFactory;

using Internal.TypeSystem;
using Internal.TypeSystem.Ecma;

using Xunit;

namespace ILCompiler.ReadyToRun.Tests;

public class MethodWithTokenKeyTests
{
    [Fact]
    public void KeyPreservesMethodIdentity()
    {
        var context = ReadyToRunLibraryRootProviderTests.CreateContext();
        MetadataType objectType = context.SystemModule.GetType("System"u8, "Object"u8);
        var method = (EcmaMethod)objectType.GetMethod("ToString"u8, null);
        var otherMethod = (EcmaMethod)objectType.GetMethod("GetHashCode"u8, null);
        ModuleToken token = new(method.Module, method.Handle);
        ModuleToken otherToken = new(otherMethod.Module, otherMethod.Handle);
        TypeDesc constrainedType = context.GetWellKnownType(WellKnownType.Int32);

        MethodWithTokenKey key = new(method, token, null, false, null);
        MethodWithTokenKey same = new(new MethodWithToken(method, token, null, false, null));
        Assert.Equal(key, same);
        Assert.Equal(key.GetHashCode(), same.GetHashCode());
        Assert.Equal(new MethodWithToken(key), new MethodWithToken(same));

        Assert.NotEqual(key, new MethodWithTokenKey(otherMethod, otherToken, null, false, null));
        Assert.NotEqual(key, new MethodWithTokenKey(method, otherToken, null, false, null));
        Assert.NotEqual(key, new MethodWithTokenKey(method, token, constrainedType, false, null));
        Assert.NotEqual(key, new MethodWithTokenKey(method, token, null, true, null));
        Assert.NotEqual(key, new MethodWithTokenKey(method, token, null, false, null, forceOwningTypeFromMethodDesc: true));
    }

    [Fact]
    public void KeyPreservesDevirtualizedOwningType()
    {
        var context = ReadyToRunLibraryRootProviderTests.CreateContext();
        MetadataType list = context.SystemModule.GetType("System.Collections.Generic"u8, "List`1"u8);
        TypeDesc intType = context.GetWellKnownType(WellKnownType.Int32);
        TypeDesc stringType = context.GetWellKnownType(WellKnownType.String);
        InstantiatedType intList = list.MakeInstantiatedType(new[] { intType });
        InstantiatedType stringList = list.MakeInstantiatedType(new[] { stringType });
        var definition = (EcmaMethod)list.GetMethod("Add"u8, null);
        MethodDesc method = intList.GetMethod("Add"u8, null);
        ModuleToken token = new(definition.Module, definition.Handle);

        MethodWithTokenKey intKey = new(method, token, intType, false, intList, devirtualizedMethodOwner: intList);
        MethodWithTokenKey stringKey = new(method, token, intType, false, stringList, devirtualizedMethodOwner: stringList);
        Assert.Same(intList, intKey.OwningType);
        Assert.Same(stringList, stringKey.OwningType);
        Assert.NotEqual(intKey, stringKey);
        Assert.NotEqual(new MethodWithToken(intKey), new MethodWithToken(stringKey));
    }

    [Fact]
    public void EntrypointKeyPreservesImportFlags()
    {
        var context = ReadyToRunLibraryRootProviderTests.CreateContext();
        MetadataType objectType = context.SystemModule.GetType("System"u8, "Object"u8);
        var method = (EcmaMethod)objectType.GetMethod("ToString"u8, null);
        MethodWithTokenKey methodKey = new(method, new ModuleToken(method.Module, method.Handle), null, false, null);

        NodeFactory.MethodEntrypointKey key = new(methodKey, false, false, false);
        NodeFactory.MethodEntrypointKey same = new(methodKey, false, false, false);
        Assert.Equal(key, same);
        Assert.Equal(key.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(key, new NodeFactory.MethodEntrypointKey(methodKey, true, false, false));
        Assert.NotEqual(key, new NodeFactory.MethodEntrypointKey(methodKey, false, true, false));
        Assert.NotEqual(key, new NodeFactory.MethodEntrypointKey(methodKey, false, false, true));
    }
}
