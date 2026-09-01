CKEDITOR.dtd.$removeEmpty['i'] = false;

CKEDITOR.editorConfig = function (config) {
	// %REMOVE_START%
	// The configuration options below are needed when running CKEditor from source files.
    config.plugins = 'dialogui,dialog,about,a11yhelp,dialogadvtab,basicstyles,bidi,blockquote,notification,button,toolbar,clipboard,panelbutton,panel,floatpanel,colorbutton,colordialog,templates,menu,contextmenu,copyformatting,div,resize,elementspath,enterkey,entities,popup,filebrowser,find,fakeobjects,flash,floatingspace,listblock,richcombo,font,forms,format,horizontalrule,htmlwriter,iframe,wysiwygarea,indent,indentblock,indentlist,smiley,justify,menubutton,language,link,list,liststyle,magicline,maximize,newpage,pagebreak,pastetext,pastefromword,preview,print,removeformat,save,selectall,showblocks,showborders,sourcearea,specialchar,scayt,stylescombo,tab,table,tabletools,tableselection,undo,wsc,imageresize,lineutils,widgetselection,widget,html5video,slideshow,youtube';
    config.extraPlugins = 'autoembed,autolink,notificationaggregator,codesnippet,embedbase,embedsemantic,uploadwidget,filetools,uploadfile,image2';
    config.skin = 'moono-lisa';
    config.width = 'auto';
    config.height = '300px';
    var location = window.location.href;
    var fileLocationPath = "";
    var count = location.match(/\//g).length;
    var num_slashes = count >= 5 ? count - 5 : count - 4;
    for (var i = 0; i <= num_slashes; i++) {
        fileLocationPath += "../";
    }
    config.protectedSource.push(/<i[^>]*><\/i>/g);
        config.toolbarGroups = [
            { name: 'document', groups: ['mode'] },
            { name: 'editing', groups: ['spellchecker', 'editing'] },
            { name: 'basicstyles', groups: ['basicstyles'] },
            { name: 'paragraph', groups: ['list', 'indent', 'blocks', 'align', 'bidi', 'paragraph'] },
            { name: 'insert', groups: ['insert'] },
            { name: 'styles', groups: ['styles', 'colors'] },
            { name: 'tools', groups: ['tools'] },
            { name: 'others', groups: ['others'] },
            { name: 'links', groups: ['Link', 'Unlink', 'Anchor'] }
        ];
    config.removeButtons = 'Font,Save,NewPage,Preview,Print,PasteFromWord,Cut,Copy,Paste,PasteText,Find,Replace,SelectAll,Form,Checkbox,Radio,TextField,Textarea,Select,Button,ImageButton,HiddenField,CopyFormatting,RemoveFormat,Strike,CreateDiv,Language,BidiRtl,BidiLtr,Anchor,Flash,HorizontalRule,Smiley,SpecialChar,PageBreak,Iframe,FontSize,Styles,ShowBlocks,About,Templates,Outdent,Indent,Subscript,Superscript';
};

    //config.font_style =
    //    {
    //        element: 'span',
    //        styles: { 'font-family': '#Verdana' },
    //        overrides: [{ element: 'font', attributes: { 'face': null } }]
    //    };
    //config.font_style =
    //    {
    //        element: 'p',
    //        styles: { 'font-family': '#Verdana' },
    //        overrides: [{ element: 'font', attributes: { 'face': null } }]
    //    };
    // %REMOVE_END%
	// Define cjuanges to default configuration here. For example:
	// config.language = 'fr';
	// config.uiColor = '#AADC6E';
//var fontsizevariable = 20;
//var fontfamilyvariable = 'graphik';
//CKEDITOR.on('instanceReady', function (ev) {
//    ev.editor.dataProcessor.htmlFilter.addRules({
//        elements: {
//            p: function (e) { e.attributes.style = 'font-size:' + fontsizevariable + 'px; font-family:' + fontfamilyvariable + ';'; }
//        }
//    });
//});
