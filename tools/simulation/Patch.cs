// Build-time patch for the pinned RC1 Windows player. Uses the bundled Cecil assembly.
using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class Patch {
    static void Main(string[] paths) {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(System.IO.Path.GetDirectoryName(paths[0]));
        using (var a = AssemblyDefinition.ReadAssembly(paths[0], new ReaderParameters { AssemblyResolver=resolver })) {
            var m = a.MainModule;
            var t = m.GetType("MyRuntimeTest");
            var save = t.Methods.Single(x=>x.Name=="UpdateExcel");
            var played = t.Fields.Single(x=>x.Name=="played");
            var finished = t.Fields.Single(x=>x.Name=="finished");
            var tasks = t.Fields.Single(x=>x.Name=="tasks");
            var label = t.Fields.Single(x=>x.Name=="TMP_Text");
            var setter = t.Methods.Single(x=>x.Name=="DisplayTime").Body.Instructions
                .Select(i=>i.Operand as MethodReference).First(r=>r!=null && r.Name=="set_text");
            var il=save.Body.GetILProcessor();
            var start=save.Body.Instructions.First();
            var firstSave=il.Create(OpCodes.Ldarg_0);
            // PauseMenu.EndGame also calls this method. Suppress the subsequent timer save.
            foreach(var i in new[]{
                il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,played),
                il.Create(OpCodes.Brfalse,firstSave),il.Create(OpCodes.Ret),
                firstSave,il.Create(OpCodes.Ldc_I4_1),il.Create(OpCodes.Stfld,played),
                il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,tasks),
                il.Create(OpCodes.Ldc_I4,13),il.Create(OpCodes.Beq,start),
                il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldc_I4_0),il.Create(OpCodes.Stfld,finished),
                il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,label),
                il.Create(OpCodes.Ldstr,"DNF"),il.Create(OpCodes.Callvirt,setter)
            }) il.InsertBefore(start,i);
            a.Write(paths[1]);
        }
    }
}
