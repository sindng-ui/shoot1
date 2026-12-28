using System.Collections.Generic;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Non-singleton O(1) zero-GC boss pattern plugin dispatcher supporting all 7 standard boss archetypes
    /// plus OCP BossVariantId Mid-Boss controllers (Magma Colossus, Void Executor).
    /// </summary>
    public sealed class BossPatternDispatcher
    {
        private readonly List<IBossPatternController>[] _registry = new List<IBossPatternController>[MonsterArchetypeCatalog.ArchetypeCount];
        private readonly List<IBossVariantPatternController>[] _variantRegistry = new List<IBossVariantPatternController>[BossEncounterCatalog.VariantCount];
        private readonly List<IBossPatternController> _activeControllers = new List<IBossPatternController>(12);

        public int ActiveCount => _activeControllers.Count;

        public void Register(IBossPatternController controller)
        {
            if (controller == null) return;

            if (controller is IBossVariantPatternController variantCtrl)
            {
                for (int i = 1; i < BossEncounterCatalog.VariantCount; i++)
                {
                    BossVariantId v = (BossVariantId)i;
                    if (variantCtrl.SupportsVariant(v))
                    {
                        RegisterVariant(v, variantCtrl);
                    }
                }
                return;
            }

            for (int i = 0; i < MonsterArchetypeCatalog.ArchetypeCount; i++)
            {
                MonsterType type = (MonsterType)i;
                if (controller.Supports(type))
                {
                    Register(type, controller);
                }
            }
        }

        public void RegisterVariant(BossVariantId variant, IBossVariantPatternController controller)
        {
            if (controller == null || variant == BossVariantId.None) return;
            int idx = (int)variant;
            if ((uint)idx >= (uint)_variantRegistry.Length) return;

            var list = _variantRegistry[idx];
            if (list == null)
            {
                list = new List<IBossVariantPatternController>(2);
                _variantRegistry[idx] = list;
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], controller)) return;
            }
            list.Add(controller);
        }

        public bool HasVariantControllerFor(BossVariantId variant)
        {
            int idx = (int)variant;
            if ((uint)idx >= (uint)_variantRegistry.Length) return false;
            var list = _variantRegistry[idx];
            return list != null && list.Count > 0;
        }

        public void Register(MonsterType bossType, IBossPatternController controller)
        {
            if (controller == null) return;
            int idx = (int)bossType;
            if ((uint)idx >= (uint)_registry.Length) return;

            var list = _registry[idx];
            if (list == null)
            {
                list = new List<IBossPatternController>(2);
                _registry[idx] = list;
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], controller)) return;
            }
            list.Add(controller);
        }

        public bool HasControllerFor(MonsterType bossType)
        {
            int idx = (int)bossType;
            if ((uint)idx >= (uint)_registry.Length) return false;
            var list = _registry[idx];
            return list != null && list.Count > 0;
        }

        public int GetRegisteredControllerCount(MonsterType bossType)
        {
            int idx = (int)bossType;
            if ((uint)idx >= (uint)_registry.Length) return 0;
            var list = _registry[idx];
            return list != null ? list.Count : 0;
        }

        public bool TryBind(in BossPatternBindContext ctx)
        {
            if (ctx.Boss == null) return false;

            if (ctx.Boss.BossVariant != BossVariantId.None)
            {
                int vIdx = (int)ctx.Boss.BossVariant;
                if ((uint)vIdx < (uint)_variantRegistry.Length)
                {
                    var vList = _variantRegistry[vIdx];
                    if (vList != null && vList.Count > 0)
                    {
                        bool anyVariantBound = false;
                        for (int i = 0; i < vList.Count; i++)
                        {
                            var ctrl = vList[i];
                            if (ctrl == null) continue;
                            ctrl.Bind(in ctx);
                            AddActiveIfMissing(ctrl);
                            anyVariantBound = true;
                        }
                        if (anyVariantBound) return true;
                    }
                }
            }

            int idx = (int)ctx.Boss.Type;
            if ((uint)idx >= (uint)_registry.Length) return false;

            var list = _registry[idx];
            if (list == null || list.Count == 0) return false;

            bool anyBound = false;
            for (int i = 0; i < list.Count; i++)
            {
                var ctrl = list[i];
                if (ctrl == null) continue;
                ctrl.Bind(in ctx);
                AddActiveIfMissing(ctrl);
                anyBound = true;
            }
            return anyBound;
        }

        public void Tick(float dt)
        {
            if (_activeControllers.Count == 0 || dt <= 0f) return;

            for (int i = _activeControllers.Count - 1; i >= 0; i--)
            {
                var ctrl = _activeControllers[i];
                if (ctrl == null || !ctrl.IsActive)
                {
                    ctrl?.Clear();
                    _activeControllers.RemoveAt(i);
                    continue;
                }

                ctrl.Tick(dt);

                if (!ctrl.IsActive)
                {
                    ctrl.Clear();
                    _activeControllers.RemoveAt(i);
                }
            }
        }

        public void ClearAll()
        {
            for (int i = _activeControllers.Count - 1; i >= 0; i--)
            {
                _activeControllers[i]?.Clear();
            }
            _activeControllers.Clear();
        }

        private void AddActiveIfMissing(IBossPatternController controller)
        {
            for (int i = 0; i < _activeControllers.Count; i++)
            {
                if (ReferenceEquals(_activeControllers[i], controller)) return;
            }
            _activeControllers.Add(controller);
        }
    }
}
