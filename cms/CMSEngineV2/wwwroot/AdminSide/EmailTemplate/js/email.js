// sourcearea if we don't need the html editor just place this in remove plugin'
$(document).ready(function () {

    var location = window.location.protocol + "//" + window.location.host;
    CKEDITOR.replace('Content', {
        removePlugins: 'image2,uploadfile,uploadwidget,html5video,slideshow',
        extraAllowedContent: {
            'p': { styles: '*', attributes: '*', classes: '*' },
            'table': { styles: '*', attributes: '*', classes: '*' },
            'td': { styles: '*', attributes: '*', classes: '*' },
            'tr': { styles: '*', attributes: '*', classes: '*' },
            'tbody': { styles: '*', attributes: '*', classes: '*' },
            'h2': { styles: '*', attributes: '*', classes: '*' },
            'h3': { styles: '*', attributes: '*', classes: '*' },
            'h1': { styles: '*', attributes: '*', classes: '*' },
            'h4': { styles: '*', attributes: '*', classes: '*' }
        },

        filebrowserBrowseUrl: location + "/FileUpload/GetAllUploadedVideos",
        filebrowserUploadUrl: location + "/FileUpload/UploadVideo",
        filebrowserImageBrowseUrl: location + "/FileUpload/GetAllUploadedImages",
        filebrowserImageUploadUrl: location + "/FileUpload/UploadSiteImage",
    });

    var editor = CKEDITOR.instances.Content;
    editor.on('key', function (evt) {
        let id = $("#btn_texteditor").attr('data-edittextid');
        $("#" + id).find('.block').find('.text-block').html(evt.editor.getData());
    });
    Sortable.create(testbody, {
        group: "sorting",
        sort: true
    });


    var getAllSectionName = window.document.getElementsByClassName('block-item');
    $(getAllSectionName).each(function () {
        var sectionName = $(this).attr('data-sectionname');
        getHtml(sectionName);
    });

    let templateid = $("#TemplateID").val();
    if (templateid == 0) {
        $("#testbody").html($("#emptyblock").html());
    }
    $("select").material_select();
    // dragElement(document.getElementById("separator"), "H");


});

$(".block-item").draggable({
    helper: "clone",
    /*  connectToSortable: "#body"*/
});
$("#testbody").droppable({
    drop: function (event, ui) {
        let html = ui.draggable[0];
        addContent("testbody", html);
    }
});
//$("#testbody").sortable();

function Showblock() {
    $("#nav-home-tab").click();
    $("#texteditor").hide();
    $("#imagestyle").hide();
    $("#btn_div").hide();
    $("#emailBodyDiv").hide();
}

function generateid() {
    let uniqueid = new Date().getTime();
    return uniqueid;
}
function addContent(sectionid, html) {
    let $phtml = "";
    if (html.nodeName == "DIV") {
        let edit = "";
        let sectiontype = html.outerText.toLowerCase();
        if ("button" == sectiontype) {
            edit = "editbutton";
        } else if (sectiontype == "image") {
            edit = "editimage";
        } else if (sectiontype == "text") {
            edit = "edittext";
        } else if (sectiontype == "divider") {
            edit = "editdivider";
        }
        let id = generateid();
        html = html.lastElementChild.innerHTML.replace("replaceid", id);
        let $phtml = html;
        let creatediv = `<a href="javascript:void(0);" class="move"><i class="fa  fa-arrows-alt"></i></a></a>`;
        creatediv += `<a href="javascript:void(0);" class="${edit}"><i class="fa fa-solid fa-pencil"></i></a>`;
        creatediv += `<a href="javascript:void(0);" class="copy"><i class="fa fa-regular fa-copy"></i></a>`;
        creatediv += `<a href="javascript:void(0);" class="deleteblock"><i class="fa fa-solid fa-trash"></i></a>`;

        $("#" + sectionid).append("<tr><td>" + $phtml + "</td></tr>");
        $("#" + id).find('.block').find('.edit-block').html(creatediv);
    } else {
        $("#" + sectionid).append($phtml);
    }
    checkEmptyblock(sectionid);

}
function showBodyStyle() {
    $("#emailBodyDiv").show();
}

$(document).on('click', '.edittext', function () {
    let txt = $(this).closest('.edit-block').closest('.block').find('.text-block').html();
    let id = $(this).closest('.edit-block').closest('.block').closest('.need-to-edit').attr('id');
    CKEDITOR.instances['Content'].setData(txt);
    $("#btn_texteditor").attr('data-edittextid', id);
    Showblock();
    $("#texteditor").show();
    $("#nav-profile-tab").click();
    showBodyStyle();
})
$(document).on('click', '.editimage', function () {
    let img = $(this).closest('.edit-block').closest('.block').find(".imagediv").find('img');
    image = img.attr('src');
    let id = $(this).closest('.edit-block').closest('.block').closest('.need-to-edit').attr('id');
    $("#imagepreview").attr('src', image);
    let width = img[0].style.width;
    let radius = img[0].style.borderRadius;
    $("#imageresize").val(width.replace('%', ''));
    $("#imageRoundedCorner").val(radius.replace('%', ''));
    $("#imageresize").attr('data-imageid', id);
    $("#imageRoundedCorner").attr('data-imageid', id);
    $("#btnimage_btn_editor").attr('data-imageid', id);
    Showblock();
    $("#imagestyle").show();
    $("#nav-profile-tab").click();
})

$("#imageresize").on('input', function () {
    let range = $(this).val();
    let id = $(this).attr('data-imageid');
    $("#" + id).find('.block').find('.imagediv').find('img');
    range = parseInt(range);
    $("#" + id).find('.block').find('.imagediv').find('img').css('width', range + '%');
    $("#" + id).find('.block').find('.imagediv').find('img').css({
        'height': 'auto',
        'padding-bottom': '0',
        'display': 'inline !important',
        'vertical-align': 'bottom'
    });
});
$("#imageRoundedCorner").on('input', function () {
    var range = $(this).val();
    let id = $(this).attr('data-imageid');
    $("#" + id).find('.block').find('.imagediv').find('img').css('border-radius', range + "%");
});
$("#imageupload").change(function () {
    var files = this.files[0];
    var data = new FormData();
    data.append("UploadLocation", "\\media\\emailimages\\");
    data.append("FileInitials", "emailimages");
    data.append('file', files);
    $.ajax({
        type: "POST",
        url: `/FileUpload/UploadFilesWihtLocation`,
        contentType: false,
        processData: false,
        data: data,
        success: function (result) {
            var host = window.location.origin;
            var url = host + result[0].replace('\',' / '');
            $("#imagepreview").attr('src', url);
            $("#" + currentdivelement).find('.imagePlaceholder').find('img').attr('src', url);
        }
    });
});


$(document).on('click', '#btn_texteditor', function () {
    var value = CKEDITOR.instances.Content.getData();
    let id = $("#btn_texteditor").attr('data-edittextid');
    $("#" + id).find('.block').find('.text-block').html(value);
    Showblock();
})
$("#roundedcorner").on('input', function () {
    var range = $(this).val();
    let id = $("#btnsavebtn").attr('data-btnid');
    $("#" + id).find('.block').find('.button').find('a').css('border-radius', range + "px");
});

$(document).on('click', '.deleteblock', function () {
    $(this).closest('.edit-block').closest('.block').closest('.need-to-edit').remove();
})
$(document).on('click', '.copy', function () {
    let id = $(this).closest('.edit-block').closest('.block').closest('.need-to-edit').attr('id');
    let clone = $(this).closest('.edit-block').closest('.block').closest('.need-to-edit').clone();
    clone.attr('id', generateid());
    $(clone).insertAfter("#" + id);

})

$("#imageupload").change(function () {
    var files = this.files[0];
    var data = new FormData();
    data.append("UploadLocation", "\\media\\emailimages\\");
    data.append("FileInitials", "emailimages");
    data.append('file', files);
    $.ajax({
        type: "POST",
        url: `/admin/emailtemplate/UploadImage`,
        contentType: false,
        processData: false,
        data: data,
        success: function (result) {
            var url = result.replace('\',' / '');
            $("#imagepreview").attr('src', url);
            let id = $("#btnimage_btn_editor").attr('data-imageid');
            $("#" + id).find('.block').find('.imagediv').find('img').attr('src', url);
        }
    });
});

$("#btnalignment").change(function () {
    let val = $(this).val();
    let id = $("#btnsavebtn").attr('data-btnid');
    let button = $("#" + id).find('.block').find('.button');
    button.css("justify-content", val);
    button.css("text-align", val);
})
$("#btnemailbgColor").change(function () {
    let val = $(this).val();
    $("#emailbody").css("background-color", val);
})


$("#btnbgColor").change(function () {
    var val = $(this).val();
    let id = $("#btnsavebtn").attr('data-btnid');
    $("#btncolorbgval").val(val);
    let button = $("#" + id).find('.block').find('.button').find('a');
    button.css("background-color", val);

});
$("#textColor").change(function () {
    var val = $(this).val();
    let id = $("#btnsavebtn").attr('data-btnid');
    $("#textColor").val(val);
    let button = $("#" + id).find('.block').find('.button').find('a');
    button.css("color", val);
});

$("#paddingButton").change(function () {
    var padding = $(this).val();
    let id = $("#btnsavebtn").attr('data-btnid');
    var button = $("#" + id).find('.block').find('.button').find('a');
    button.css("padding-top", padding + "px");
    button.css("padding-bottom", padding + "px");
    button.css("padding-left", parseInt(padding) + 5 + "px");
    button.css("padding-right", parseInt(padding) + 5 + "px");
})

$("#btnsize").change(function () {
    var width = $(this).val();
    let id = $("#btnsavebtn").attr('data-btnid');
    var button = $("#" + id).find('.block').find('.button').find('a');
    if (width == "F") {
        button.css("width", "100%");
    } else {
        button.css("width", "auto");
    }
});

$("#btnLinkval").keyup(function () {
    let val = $(this).val();
    let id = $("#btnsavebtn").attr('data-btnid');
    $("#" + id).find('.block').find('.button').find('a').attr('href', val);
});
$("#btntxtval").keyup(function () {
    let val = $(this).val();
    let id = $("#btnsavebtn").attr('data-btnid');
    $("#" + id).find('.block').find('.button').find('a').text(val);
})

$(".email-block-btn-save").click(function () {
    Showblock();
})
$(document).on('click', '.editbutton', function () {
    let id = $(this).closest('.editbutton').closest('.block').closest('.need-to-edit').attr('id');
    let text = $(this).closest('.editbutton').closest('.block').find('.button').find('a').text();
    $("#btntxtval").val(text);
    let href = $(this).closest('.editbutton').closest('.block').find('.button').find('a').attr('href');
    $("#btnLinkval").val(href);
    let bgcolor = $(this).closest('.editbutton').closest('.block').find('.button').find('a')[0].style.backgroundColor;
    let textColor = $(this).closest('.editbutton').closest('.block').find('.button').find('a')[0].style.color;
    let btnalignment = $(this).closest('.editbutton').closest('.block').find('.button')[0].style.justifyContent
    $("#bgColor").val(bgcolor);
    $("#textColor").val(textColor);
    $("#btnalignment").val(btnalignment);
    $("#btnsavebtn").attr('data-btnid', id);
    Showblock();
    $("#btn_div").show();
    $("#nav-profile-tab").click();


});
function checkEmptyblock(sectionid) {
    var emptyblock = $("#emptyblock").html();
    var body = $("#testbody").find('.block').html();
    if ("testbody" == sectionid || sectionid == "") {
        if (body == undefined || body.length == 0) {
            $("#testbody").html(emptyblock);
        } else {
            var hasempty = $("#testbody").find('.block').html();
            if (hasempty == "") {
                $("#testbody").html(emptyblock)
            } else {

                $("#testbody").find('.h1_remove').remove();
            }
        }
    }
}




$(document).on('click', '#submitemailtemplate', function () {
    let TemplateName = $("#TemplateName").val();
    let TemplateID = $("#TemplateID").val();
    let subject = $("#subjectid").val();
    let templateType = $("#TemplateTypeid").val();
    let emailTemplate = $("#emailtemplatebody").html();

    if (TemplateName == undefined || TemplateName == "") {
        $("#TemplateNameerror").html("Template Name is required.");
        return;
    }
    if (subject == undefined || subject == "") {
        $("#subjecterror").html("Subject is required.")
        return;
    }
    if (templateType == undefined || templateType == "") {
        $("#subjecterror").html("Template Type is required.");
        return;
    }
    let objEmailTemplate = {
        TemplateName: TemplateName,
        Template: emailTemplate,
        EmailSubject: subject,
        TemplateID: TemplateID,
        TemplateType: templateType
    };

    $.ajax({
        type: "Post",
        url: `/email/newtemplate`,
        async: false,
        data: JSON.stringify(objEmailTemplate),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (data) {
            if (data) {
                window.location.href = "/email/emailtemplatelist";
            } else {
                alert("Unabl to create the Email Template");
            }

        },
        beforeSend: function () {
        }, complete: function () {
        },
        error: function (xhr) {
        }
    });


});

function getHtml(sectionName) {
    var secname = sectionName;
    $.ajax({
        type: "Get",
        url: `/email/piececontent?sectionName=` + sectionName,
        async: false,
        //data: param,
        contentType: "application/json; charset=utf-8",
        dataType: "html",
        success: function (data) {
            var constructdiv = `<div class="need-to-edit" id="replaceid" >`;
            var creatediv = constructdiv + data + "</div>";
            $("#" + secname).html(creatediv);
        },
        beforeSend: function () {
        }, complete: function () {
        },
        error: function (xhr) {
        }
    });
}
$('[data-toggle="modal"]').click(function () {
    let traget = $(this).attr('data-target');
    $(traget).css("display", 'block');
    $(traget).addClass("show");
    
});

$('[data-toggle="tab"]').click(function () {
    $(".nav-item").removeClass("active");
    $(".tab-pane").removeClass("active");
    $(".tab-pane").removeClass("show");
    $(this).addClass("active");
    $($(this).attr('href')).addClass("active show");
});