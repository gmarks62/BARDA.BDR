import * as React from "react";
import { ITextFieldProps, TextField } from "office-ui-fabric-react";

export interface NumberInputProps {
  value: number | null;
  onChange: (newValue: number | null) => void;
  textFieldProps?: ITextFieldProps;
  decimalPlaces: number;
  backgroundColor: string;
  fontColor:string;
  controlEnabled:boolean,
  hasDecimalPlaces:boolean 
}

///////////////////////////////////////////////////////////////////////////////////////////////////
export interface NumberInputState {
  //isEditing: boolean;
  textValue?: string;
  numberValue: number | null;
}

///////////////////////////////////////////////////////////////////////////////////////////////////
export class NumberInput extends React.Component<NumberInputProps, NumberInputState> {
  private isEditing = false;
  
  constructor(props: NumberInputProps) {
    super(props);
    this.state = {    
      textValue: this.formatNumber(this.props.value),
      numberValue: this.props.value,
      
    };
  }

  ///////////////////////////////////////////////////////////////////////////////////////////////////
  onChange = (event: any, newValue?: string | undefined, fontColor?: string, backgroundColor?: string) : void => {
    this.isEditing = true;
    // Remove any non-numeric chars
    const formattedNewValue = newValue && newValue.replace(/[^0-9|.|-]/gi, "");
    let numberValue = formattedNewValue ? Number.parseFloat(formattedNewValue as string) : null;  
    this.setState({     
      textValue: formattedNewValue,
     numberValue: numberValue,
    });
  };

  ///////////////////////////////////////////////////////////////////////////////////////////////////
  onBlur = (): void => {
    if (!this.isEditing) 
        return;

    this.isEditing = false;

    if (this.props.onChange) 
        this.props.onChange(this.state.numberValue);
  };

  ///////////////////////////////////////////////////////////////////////////////////////////////////
  formatNumber(value?: number | null): string {
    
    if (value != null)
    {
      let suffix = "";
      switch(this.props.decimalPlaces)
      {
        case 1: suffix = ".0"; break;
        case 2: suffix = ".00"; break;
        case 3: suffix = ".000"; break;
        case 4: suffix = ".0000"; break;
      }

      if (value >= 0){        
        if (this.props.hasDecimalPlaces == false)
        {
          let retVal = "$".concat(value.toString().replace(/\B(?=(\d{3})+(?!\d))/g, ","));
          return retVal;
        }
        else
        {
          let retVal = "$".concat(value.toString().replace(/\B(?=(\d{3})+(?!\d))/g, ",").concat(suffix));
          return retVal;
        }        
      }
      else{
        if (this.props.hasDecimalPlaces == false)
        {
          let retVal = "";
          retVal = "($".concat(value.toString().replace(/\B(?=(\d{3})+(?!\d))/g, ",")).concat(")").replace("-",""); 
          return retVal;
        }
        else
        {
          let retVal = "";
          retVal = "($".concat(value.toString().replace(/\B(?=(\d{3})+(?!\d))/g, ",")).concat(suffix).concat(")").replace("-",""); 
          return retVal;
        }
      }
    }
    else
        return "";
  }

  ///////////////////////////////////////////////////////////////////////////////////////////////////
  render(): JSX.Element {
    const {textValue } = this.state;
    const { value,fontColor,backgroundColor} = this.props;
    return (
      <TextField
        placeholder="---" 
        disabled = {this.props.controlEnabled}
        value={this.isEditing ? textValue : this.formatNumber(value)}
        onBlur={this.onBlur}
        onChange={this.onChange}
        {...this.props.textFieldProps}
        style={{backgroundColor: backgroundColor, color: fontColor}} 
      ></TextField>
    );
  }
}
