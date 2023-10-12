import * as React from "react";
import { ITextFieldProps, TextField } from "office-ui-fabric-react";


export interface TextInputProps {
  value: string | null;
  onChange: (newValue: string | null) => void;
  textFieldProps?: ITextFieldProps; 
  backgroundColor: string;
  fontColor:string;
  controlDisabled: boolean;
  formattedTextValue: string
}

export interface TextInputState {
  //isEditing: boolean;
  textValue?: string;
  actualText: string | null;
}

export class TextInput extends React.Component<TextInputProps, TextInputState> {
  private isEditing = false;
  
  constructor(props: TextInputProps) {
    super(props);
    this.state = {    
      actualText: this.props.value,
      textValue: this.props.value ? this.props.value : ""
    };
  }

  onChange = (event: any, newValue?: string | undefined, fontColor?: string, backgroundColor?: string) : void => {
    this.isEditing = true;
    //determine field type and format accordingly
    this.setState({     
      textValue: newValue, //formatted value
      actualText: newValue ? newValue : "", //raw value
    });
  }; 

  onBlur = (): void => {
    if (!this.isEditing) 
        return;

    this.isEditing = false;

    if (this.props.onChange) 
        this.props.onChange(this.state.actualText);
  };

  render(): JSX.Element {
    const {textValue } = this.state;
    const { value,fontColor,backgroundColor} = this.props;
    return (
      <TextField
        placeholder="---"
        disabled= {this.props.controlDisabled}       
        value= {this.props.formattedTextValue ? this.props.formattedTextValue : textValue}
        onBlur={this.onBlur}
        onChange={this.onChange}
        {...this.props.textFieldProps}
        style={{backgroundColor: backgroundColor, color: fontColor}} 
      ></TextField>
    );
  }
}