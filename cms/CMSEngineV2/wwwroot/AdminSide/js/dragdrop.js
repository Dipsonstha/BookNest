var ids = [];
$.each($('ol.simple_with_drop div.sectionid'), function () {
    ids.push($(this).attr('data-sectionid'));
});
$(".simple_with_drop").sortable({
    group: 'no-drop',
    handle: 'i.fa-arrows-alt',
    onDragStart: function ($item, container, _super) {
        // Duplicate items of the no drop area
        if (!container.options.drop)
            $item.clone().insertAfter($item);
        _super($item, container);
    },
});
$(document).on("change", "select.Type", function () {
    $(".second").sortable({
        group: 'no-drop',
        handle: 'i.fa-arrows-alt',
        onDragStart: function ($item, container, _super) {
            // Duplicate items of the no drop area
            if (!container.options.drop)
                $item.clone().insertAfter($item);
            _super($item, container);
        },
    });

});
$("ol.simple_with_no_drop").sortable({
    group: 'no-drop',
    drop: false,

});
$("ol.simple_with_no_drag").sortable({
    group: 'no-drop',
    drag: false

});

$(document).on('click', '.delete', function () {
    item = $(this).parent();
    item.remove();

});
$(document).ready(function () {
    $(".Type").change(function () {
        var size = $('select.Type').val();
        var bannersection
        //var size = "fifty";
        if (size === "fifty") {
            $(".simple_with_drop").removeClass("full");
            $(".card.DragDrop").removeClass("mdl-cell--12-col");
            $(".card.DragDrop").addClass("mdl-cell--6-col");
            $(".card.DragDrop").attr("id", "col1");
            console.log("check");
            bannersection = $(".banner-section").html();
            var newbannersection = bannersection.replace("col1", "col" + 2);
            $(".banner-section").append(newbannersection);
            ///* $(".banner-section").append(bannersection*/);
            $("#col1 ol").addClass("first");
            $("#col2 ol").addClass("second");

        }
        if (size === "default") {
            location.reload();
            //$(".card.DragDrop" ).removeClass( "col-lg-6" );
            // $(".card.DragDrop").addClass("col-lg-12");
        }
    });

    var vals = [];
    var Description = [];
    function postData() {

        var Descriptions;
        var htmlend;
        var htmlstart;
        var rowstart;
        var rowend;
        var htmlmiddle;
        var Desc = [];
        var category = 2002;
        if ($("select.Type").val() === "fifty") {
            htmlstart = '<div class="mdl-cell--6-col fifty">';
            htmlend = '</div>';

            var j = Description.length;
            for (var i = 0; i < j; i++) {
                htmlmiddle = '';
                htmlmiddle = Description[i];
                Desc.push(htmlstart + htmlmiddle + htmlend);
            }
            Descriptions = Desc.join(" ");
            rowstart = '<div class="mdl-grid">';
            rowend = '</div>';
            Descriptions = rowstart + Descriptions + rowend;
        } else {
            Descriptions = Description.join(" ");
        }

        var names = "MainBanner";
        var sectionid = "saverBanner_button";
        var sectionpage = {
            SectionGUID: "C661249A-75FE-4783-9D51-E93A9F67F986",
            Category: category,
            SectionName: names,
            Description: Descriptions
        }
        $.ajax({
            type: "POST",
            url: "/websitepage/NewBannerSection",
            datatype: "json",
            contentType: "application/json; charset=utf-8",
            data: JSON.stringify(sectionpage),
            success: function (result) {
                if (result == 1) {
                    message = 'Your data has been Successfully Added'
                } else if (result == 2) {
                    message = 'Your changes have been successfully saved.'
                } else {
                    message = 'Error !!! Something went wrong.'
                }

                var msgclass = "alert-danger";
                if (result == 1) {
                    msgclass = "alert-success";
                }

                var alertmessage = `'<div class="alert ${msgclass} alert-dismissible text-center" style="text-align:center; font-size:17px;" role="alert">`;
                alertmessage += `<span class="closebtn" onclick="this.parentElement.style.display='none';">&times;</span>`;
                alertmessage += message + '</div>';
                $("#mastermsg").html(alertmessage);
                setTimeout(function () {
                    $('#mastermsg').html('');
                }, 1000);
            }, error: function (err) {
                console.log(err);
            }

        })
    }
    $("#saverBanner_button").click(function () {
        
        vals = [];
        $.each($('ol.simple_with_drop.first div.description'), function (ind) {
            $(this).attr('id', 'content-' + parseInt(ind + 1));

        });
        $.each($('ol.simple_with_drop.first div.description'), function () {
            var Desc = $.parseHTML($(this).html());
            for (var i = 0, n = Desc.length; i < n; i++) {
                vals.push(Desc[i].nodeValue);
            }
            Description = vals;
        });

        postData();


    });

});




