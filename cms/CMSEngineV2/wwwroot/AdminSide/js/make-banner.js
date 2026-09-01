$(document).ready(function () {
    $(document).on("click", '.removebanner', function () {
        $(this).closest('.mdl-grid').remove();
    });
    var locations = window.location.protocol + "//" + window.location.host;
    var imagesPreview = function (imgpath, contentinput) {
        var divhtml = '';
        for (i = 0; i < imgpath.length; i++) {
            var image = imgpath[i].toString();
            divhtml = `<div class="container input-field">`
            divhtml += `<a href="${image}" data-lightbox="LogoPathForDocumentHeader" class="img-a-div">`
            divhtml += `<img src="${image}" height="70" id="documentheaderlogo" class="img-a-div upimage" />`
            divhtml += `</a>`
            divhtml += `<input class="mdl-textfield__input title" type="text"  placeholder="Title" name="Titles[${i}]" />`;
            divhtml += `<input class="mdl-textfield__input description" type="text" placeholder="Description" name="Descriptions[${i}]" />`;
            divhtml += `<input class="mdl-textfield__input link" type="text" placeholder="link" name="Links[${i}]" />`;
            divhtml += `<button type="button" class="img-remove-banner cross-button" data-remove="removedocumentheader">&times;</button>`
            divhtml += `</div>`
            $('#content').append(divhtml);
        }
    };
    function SaveBanner(imgpath) {
        imagesPreview(imgpath, '#content');
    }
    $('#filename').change(function () {
        var imgpath = [];
        var files = $('#filename')[0].files;
        for (var i = 0; i < files.length; i++) {
            var formdata = new FormData();
            formdata.append('file', $('#filename')[0].files[i]);
            $.ajax({
                type: 'POST',
                contentType: false,
                processData: false,
                cache: false,
                url: '/FileUpload/UploadFilesWihtLocation',
                data: formdata,
                success: function (data) {
                    imgpath.push(data);
                    if (imgpath.length == files.length) {
                        SaveBanner(imgpath);
                    }
                }
            });
        }
    });
    $("#submitButton").click(function () {
        $("#loader").removeClass("hide");
        let bannerImageList = [];
        for (var i = 0; i < $('img.upimage').length; i++) {
            let bannerImage = {
                Images: '',
                Descriptions: '',
                ResponsiveImage: '',
                Titles: '',
                Links: ''
            }
            bannerImage.Images = $($('img.upimage')[i]).attr('src');
            bannerImage.Titles = $($('input.title')[i]).val();
            bannerImage.Descriptions = $($('input.description')[i]).val();
            bannerImage.Links = $($('input.link')[i]).val();
            bannerImage.ResponsiveImage = $($('img.responsiveimg')[i]).attr('src');
            bannerImageList.push(bannerImage);
        }
        var bannerid = $("#BannerID").val();
        var bannername = $('input.BannerName').val().replace(" ", "");
        var bannertype = $('select.Type').val();
        var bannerimg = {
            BannerID: bannerid,
            BannerName: bannername,
            Type: bannertype,
            BannerImageDetailsList: bannerImageList,
            LinkGuid: $("#LinkGUID").val(),
            BannerHtml: ""
        };
        $.ajax({
            type: 'POST',
            datatype: "json",
            contentType: "application/json; charset=utf-8",
            url: locations + "/websitepage/_banner",
            data: JSON.stringify(bannerimg),
            success: function (data) {
                $(".bannercontent").append(data);
                bannerimg.BannerHtml = data;
                SaveBannerInfo(bannerimg);
            }
        });
    });
    function SaveBannerInfo(bannerimg) {

        if (bannerimg.bannertype === 'next') {
            $(".bannercontent").find(".bullet").remove();
        }
        if (bannerimg.bannertype === 'bullet') {
            $(".bannercontent").find(".button1,.button2").remove();
        }
        if (bannerimg.bannertype === 'none') {
            $(".bannercontent").find(".bullet,.button1,.button2").remove();
        }
        $.ajax({
            type: 'POST',
            datatype: "json",
            contentType: "application/json; charset=utf-8",
            url: locations + '/websitepage/makebanner',
            data: JSON.stringify(bannerimg),
            success: function (data) {
                $("#loader").addClass("hide");
                $(".bannercontent").find(".row").remove();
                window.location.href = '/websitepage/bannerlist';
            }
        });
    };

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
            htmlstart = '<div class="col-lg-6 col-sm-12  col-md-6 fifty" style="padding:0">';
            htmlend = '</div>';

            var j = Description.length;
            for (var i = 0; i < j; i++) {
                htmlmiddle = '';
                htmlmiddle = Description[i];
                Desc.push(htmlstart + htmlmiddle + htmlend);
            }
            Descriptions = Desc.join(" ");
            rowstart = '<div class="row">';
            rowend = '</div>';
            Descriptions = rowstart + Descriptions + rowend;
        } else {
            Descriptions = Description.join(" ");
        }

        var names = "MainBanner";
        var sectionid = "C661249A-75FE-4783-9D51-E93A9F67F986";
        var sectionpage = {
            SectionGUID: sectionid,
            Category: category,
            SectionName: names,
            Description: Descriptions
        };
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
                //console.log('Data received:');
                //console.log(result);
            }, error: function (err) {
                console.log(err);
            }

        });
    }
    $(document).on('change', '.fileresponsive', function () {
        var files = $(this)[0].files;
        var formdata = new FormData();
        let id = $(this).attr('id');
        formdata.append('file', $(this)[0].files[0]);
        $.ajax({
            type: 'POST',
            contentType: false,
            processData: false,
            cache: false,
            url: '/FileUpload/UploadFilesWihtLocation',
            data: formdata,
            success: function (data) {
                $("#responsive_"+ id).attr('href', data[0]);
                $("#responsive_" + id).find('img').attr('src', data[0]);
                $("#responsive_" + id).removeClass('hide');
                $("#" + id).closest('div').parent().find('button').removeClass('hide');
                $("#" + id).closest('div').addClass('hide');
                $("#" + id).closest('div').addClass('hide');
            }
        });
    });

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



