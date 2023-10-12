import * as React from "react";
import * as ReactDOM from "react-dom";
import { TextInput } from "./components/fieldstylercomponent";
import {IInputs, IOutputs} from "./generated/ManifestTypes";

export class AvtexFieldStyler implements ComponentFramework.StandardControl<IInputs, IOutputs> {
	_context: ComponentFramework.Context<IInputs>;
	_container: HTMLDivElement;
	textInput: HTMLInputElement;
	notifyOutputChanged: () => void;	
	TextValue: string | null;

    /**
     * Empty constructor.
     */
    constructor()
    {

    }

    /**
     * Used to initialize the control instance. Controls can kick off remote server calls and other initialization actions here.
     * Data-set values are not initialized here, use updateView.
     * @param context The entire property bag available to control via Context Object; It contains values as set up by the customizer mapped to property names defined in the manifest, as well as utility functions.
     * @param notifyOutputChanged A callback method to alert the framework that the control has new outputs ready to be retrieved asynchronously.
     * @param state A piece of data that persists in one session for a single user. Can be set at any point in a controls life cycle by calling 'setControlState' in the Mode interface.
     * @param container If a control is marked control-type='standard', it will receive an empty div element within which it can render its content.
     */
    public init(context: ComponentFramework.Context<IInputs>, notifyOutputChanged: () => void, state: ComponentFramework.Dictionary, container:HTMLDivElement): void
    {
        // Add control initialization code
		this._context = context;        
		this._container = container;
		this.notifyOutputChanged = notifyOutputChanged;        
        this.render();
    }

    /**
     * Called when any value in the property bag has changed. This includes field values, data-sets, global values such as container height and width, offline status, control metadata values such as label, visible, etc.
     * @param context The entire property bag available to control via Context Object; It contains values as set up by the customizer mapped to names defined in the manifest, as well as utility functions
     */
    public updateView(context: ComponentFramework.Context<IInputs>): void
    {
        // Add code to update control view
		this._context = context;
		this.render();               
    }

    onTextBlur = (newValue: string | null): void => {
		if (newValue == null) {
			this.TextValue = null;
		}
		else {
			this.TextValue = newValue;
		}

		this.notifyOutputChanged();
	};

    public render(): void {
		const value = this._context.parameters.value.raw;
		const fontColor = this._context.parameters.FontColor.raw;
        const backColor = this._context.parameters.BackColor.raw;

        if (fontColor != null && backColor != null){
		ReactDOM.render(
			React.createElement(TextInput, {		
				value: value,				
				fontColor: fontColor,
				backgroundColor: backColor,
				onChange: this.onTextBlur,
                controlDisabled: this._context.mode.isControlDisabled,
                formattedTextValue: this._context.parameters.value.formatted ? this._context.parameters.value.formatted : ""
			}), this._container);
        }
	}

    /**
     * It is called by the framework prior to a control receiving new data.
     * @returns an object based on nomenclature defined in manifest, expecting object[s] for property marked as “bound” or “output”
     */
    public getOutputs(): IOutputs
    {
        return {
            value: this.TextValue ?? undefined,
        };
    }

    /**
     * Called when the control is to be removed from the DOM tree. Controls should use this call for cleanup.
     * i.e. cancelling any pending remote calls, removing listeners, etc.
     */
    public destroy(): void
    {
        // Add code to cleanup control if necessary
        ReactDOM.unmountComponentAtNode(this._container);
    }
}
