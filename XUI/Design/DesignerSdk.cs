// Use the Visual Studio designer server for current WinForms projects.
#if XUI_VS_DESIGNER
global using ComponentDesigner = Microsoft.DotNet.DesignTools.Designers.ComponentDesigner;
global using ControlDesigner = Microsoft.DotNet.DesignTools.Designers.ControlDesigner;
global using ParentControlDesigner = Microsoft.DotNet.DesignTools.Designers.ParentControlDesigner;
global using SelectionRules = Microsoft.DotNet.DesignTools.Designers.SelectionRules;
global using DesignerActionHeaderItem = Microsoft.DotNet.DesignTools.Designers.Actions.DesignerActionHeaderItem;
global using DesignerActionItemCollection = Microsoft.DotNet.DesignTools.Designers.Actions.DesignerActionItemCollection;
global using DesignerActionList = Microsoft.DotNet.DesignTools.Designers.Actions.DesignerActionList;
global using DesignerActionListCollection = Microsoft.DotNet.DesignTools.Designers.Actions.DesignerActionListCollection;
global using DesignerActionMethodItem = Microsoft.DotNet.DesignTools.Designers.Actions.DesignerActionMethodItem;
global using DesignerActionPropertyItem = Microsoft.DotNet.DesignTools.Designers.Actions.DesignerActionPropertyItem;
global using DesignerActionService = Microsoft.DotNet.DesignTools.Designers.Actions.DesignerActionService;
global using DesignerActionTextItem = Microsoft.DotNet.DesignTools.Designers.Actions.DesignerActionTextItem;
global using DesignerActionUIService = Microsoft.DotNet.DesignTools.Designers.Actions.DesignerActionUIService;
#endif

#if XUI_VS_DESIGNER
global using AssociatedComponentCollection = System.Collections.Generic.IReadOnlyCollection<System.ComponentModel.IComponent>;
#else
global using AssociatedComponentCollection = System.Collections.ICollection;
#endif
