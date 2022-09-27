import * as React from "react";
import * as ReactDOM from "react-dom";
import { NumberInput } from "./components/moneystylercomponent";
import { IInputs, IOutputs } from "./generated/ManifestTypes";

export class AvtexMoneyStyler implements ComponentFramework.StandardControl<IInputs, IOutputs> {
	context: ComponentFramework.Context<IInputs>;
	container: HTMLDivElement;
	textInput: HTMLInputElement;
	notifyOutputChanged: () => void;
	NumberValue: number | null;
	TextValue: string | null;

	///////////////////////////////////////////////////////////////////////////////////////////////
	constructor() {

	}

	/**
	 * Used to initialize the control instance. Controls can kick off remote server calls and other initialization actions here.
	 * Data-set values are not initialized here, use updateView.
	 * @param context The entire property bag available to control via Context Object; It contains values as set up by the customizer mapped to property names defined in the manifest, as well as utility functions.
	 * @param notifyOutputChanged A callback method to alert the framework that the control has new outputs ready to be retrieved asynchronously.
	 * @param state A piece of data that persists in one session for a single user. Can be set at any point in a controls life cycle by calling 'setControlState' in the Mode interface.
	 * @param container If a control is marked control-type='standard', it will receive an empty div element within which it can render its content.
	 */
	///////////////////////////////////////////////////////////////////////////////////////////////
	public init(context: ComponentFramework.Context<IInputs>, notifyOutputChanged: () => void, state: ComponentFramework.Dictionary, container: HTMLDivElement) {
		this.context = context;
		this.container = container;
		this.notifyOutputChanged = notifyOutputChanged;
		this.render();
	}

	///////////////////////////////////////////////////////////////////////////////////////////////
	onBlur = (newValue: Number | null): void => {
		if (newValue == null || isNaN(Number(newValue))) {
			this.NumberValue = null;
		}
		else {
			this.NumberValue = Number(newValue);
		}

		this.notifyOutputChanged();
	};

	/**
	 * Called when any value in the property bag has changed. This includes field values, data-sets, global values such as container height and width, offline status, control metadata values such as label, visible, etc.
	 * @param context The entire property bag available to control via Context Object; It contains values as set up by the customizer mapped to names defined in the manifest, as well as utility functions
	 */
	///////////////////////////////////////////////////////////////////////////////////////////////
	public updateView(context: ComponentFramework.Context<IInputs>): void {
		this.context = context;
		
		this.render();
	}

	///////////////////////////////////////////////////////////////////////////////////////////////
	public render(): void {
		const value = this.context.parameters.value.raw;
		let style = this.CheckMaxMinValues();
		let num = this.context.parameters.value.raw;
		let hasDecs = false;
		if (num != null)
			hasDecs = Math.floor(num) == num;
		ReactDOM.render(
			React.createElement(NumberInput, {		
				value: value,				
				decimalPlaces: Number(this.context.parameters.decimalPrecision.raw),			
				fontColor: style[0],
				backgroundColor: style[1],
				onChange: this.onBlur,
				controlEnabled: this.context.mode.isControlDisabled,
				hasDecimalPlaces: hasDecs
			}), this.container);
	}

	///////////////////////////////////////////////////////////////////////////////////////////////
	public CheckMaxMinValues(): string[] {

        const breakpoint1 = this.context.parameters.Breakpoint1.raw;
        const breakpoint2 = this.context.parameters.Breakpoint2.raw;

        const zoneAFontColor = this.context.parameters.ZoneAFontColor.raw;
        const zoneBFontColor = this.context.parameters.ZoneBFontColor.raw;
        const zoneCFontColor = this.context.parameters.ZoneCFontColor.raw;

        const zoneABackColor = this.context.parameters.ZoneABackColor.raw;
        const zoneBBackColor = this.context.parameters.ZoneBBackColor.raw;
        const zoneCBackColor = this.context.parameters.ZoneCBackColor.raw;

		const value = this.context.parameters.value.raw;
		let style: string[] = ['black', 'white'];

        if (value != null){
            if (breakpoint1 != null && breakpoint2 != null){
                if (value < breakpoint1){
                    if (zoneAFontColor != null){
                        style[0] = zoneAFontColor;
                    }
                    if (zoneABackColor != null){
                        style[1] = zoneABackColor;
                    }
                }

                if (value >= breakpoint1 && value < breakpoint2){
                    if (zoneBFontColor != null){
                        style[0] = zoneBFontColor;
                    }
                    if (zoneBBackColor != null){
                        style[1] = zoneBBackColor;
                    }
                } 

                if (value > breakpoint2){
                    if (zoneCFontColor != null){
                        style[0] = zoneCFontColor;
                    }
                    if (zoneCBackColor != null){
                        style[1] = zoneCBackColor;
                    }
                } 
            }

        }
		return style;
	}

	///////////////////////////////////////////////////////////////////////////////////////////////
	public getOutputs(): IOutputs {
		return {
			value: this.NumberValue ?? undefined,
		};
	}

	///////////////////////////////////////////////////////////////////////////////////////////////
	public destroy(): void {
		ReactDOM.unmountComponentAtNode(this.container);

	}
}