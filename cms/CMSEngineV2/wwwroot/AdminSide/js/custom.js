function InitJs() {
    "use strict";

    //LEFT MOBILE MENU OPEN
    this.leftMobileMenuOpen = function () {
        $(".btn_open").click(function () {
            $(".side_bar").addClass("side_menu_active");
            // $(".sb2-1").css("left", "0");
            // $(".btn-close-menu").css("display", "inline-block");

        });
    },
        //LEFT MOBILE MENU CLOSE
        this.leftMobileMenuClose = function () {
            $(".btn_close").click(function () {

                $(".side_bar").removeClass("side_menu_active");
                // $(".sb2-1").css("left", "-350px");
                // $(".btn-close-menu").css("display", "none");
            });
            $(".left-sub-menu a").click(function () {
                $(".side_bar").removeClass("side_menu_active");
            });
        },

        //MATERIAL SELECT BOX
        this.select_box = function () {
            $('select').material_select();
        },

        //MATERIAL COLLAPSIBLE
        this.collapsibleJs = function () {
            /*$('.collapsible').collapsible();*/
        },

        //MATERIAL CHIP COMMON
        this.chipDown = function () {
            $('.chips').material_chip();
            $('.chips-initial').material_chip({
                data: [{
                    tag: 'Apple',
                }, {
                    tag: 'Microsoft',
                }, {
                    tag: 'Google',
                }],
            });
        },

        //MATERIAL CHIP PLACEHOLDER
        this.chipPlaceholder = function () {
            $('.chips-placeholder').material_chip({
                placeholder: 'Enter a tag',
                secondaryPlaceholder: '+Amini (press enter)',
            });
        },


        //MATERIAL CHIP AUTO-COMPLETE
        this.chipAutoComplete = function () {
            $('.chips-autocomplete').material_chip({
                autocompleteOptions: {
                    data: {
                        'Apple': null,
                        'Microsoft': null,
                        'Google': null
                    },
                    limit: Infinity,
                    minLength: 1
                }
            });
        },

        // SWEET ALERT JS
        this.sweetAlertJs = function () {
            setTimeout(function () {
                $('.sweet_alert').addClass('sweetAlertActive');
            }, 500);

        },

        this.addingClassFilter = function () {
            $('.filter_list').click(function () {
                $('.filter_popup_wrapper').addClass('active');
            });
            $('.filter_popup_wrapper .close_btn_wrapper a').click(function () {
                $('.filter_popup_wrapper').removeClass('active');
            });
            $('.help_list').click(function () {
                $('.help_popup_wrapper').addClass('active');
            });
            $('.help_popup_wrapper .close_btn_wrapper a').click(function () {
                $('.help_popup_wrapper').removeClass('active');
            });
        },

        // remove all .active classes when clicked anywhere
        this.appSearchJs = function () {
            let hide = true;
            $('body').on("click", function () {
                if (hide) $('.app-search').removeClass('list_active');
                hide = true;
            });

            // add and remove .active
            $('body').on('click', '#search_field', function () {

                var self = $(this);

                if (self.parent().hasClass('list_active')) {
                    $('.app-search').removeClass('list_active');
                    return false;
                }

                $('.app-search').removeClass('list_active');

                self.parent().toggleClass('list_active');
                hide = false;
            });
        },

        //action dropdown button js
        this.dropdownActionbtn = function () {
            $('.dropdown-trigger').dropdown();
        },

        // responsive mode breadcrumb
        this.breadcrumbList = function () {
            $('button.mobile_view_icon').click(function () {
                $(this).siblings('.mobile_view').toggleClass('list_active');
            });
        },

        // sidebar and header js
        this.headerSidebar = function () {
            let windowWidth = $(window).width();
            // console.log(windowWidth);
            let side_bar_width = $(".side_bar").innerWidth();
            let headerHeightJs = $(".header_wrap").innerHeight();
            let logo_width = $(".main_logo_wrapper").innerWidth();
            let sub_toggle = $(".sub_nav_toggle");

            if ($(sub_toggle).html() == undefined) {
                $(".right_side_content").addClass("btn_toggle_hide");
            }



            // $(".side_bar").css("margin-top", headerHeightJs + "px");
            // $(".nav_wrapper").css("padding-left", side_bar_width + 30 + "px");
            // $(".right_side_content").css("margin-top", headerHeightJs + "px");

            if (windowWidth < 1280) {
                $(".left-sub-menu a").click(function () {
                    $('.extra_menu_list').addClass('sub_nav_active');
                });
            }

        },

        // extra list menu js
        this.extra_menuJs = function () {

            let windowWidth = $(window).width();
            // append button in the sub nav
            $(".extra_menu_list .parent_menu > li").append("<button></button>");

            // mobile device menu
            if (windowWidth < 1280) {
                // $(".extra_menu_list.sub_list_active .parent_menu").hide();
                // $(".extra_menu_list ul.parent_menu>li>a").click(function(){
                //     $(this).siblings().slideToggle(500);
                // });
                $(".extra_menu_list ul.parent_menu>li button").click(function () {
                    $(this).toggleClass('slide_active');
                    $(this).siblings(".sub_menu").slideToggle(500);
                });

            }
        },

        // notification toggle
        this.notificationBellJs = function () {
            //     $("#b1").click(function() {
            //       $("#menu").toggle("slide");
            //       return false;
            //   });

            //     $(window).click(function() {
            //       if ($("#menu").is(":visible")) {
            //         $("#menu").toggle("slide");
            //     }
            // });
            $(".notification_wrapper .btn_notification").click(function () {
                $(this).siblings("#notify_list").slideToggle(500);
                return false;
            });

            $(window).click(function () {
                if ($("#notify_list").is(":visible")) {
                    $("#notify_list").slideUp(500);
                }
            });
        },

        this.hideBreadcrumb = function () {
            let windowWidth = $(window).width();
            let listLength = $(".desktop_view li").length;
            if (windowWidth < 1180 && windowWidth > 992) {
                if (listLength > 3) {
                    $(".desktop_view li").addClass("active");
                }
            }
        },

        this.breadcrumbMenu = function () {
            let windowScroll = $(window).scrollTop();
            //console.log(windowScroll);
            if (windowScroll > 100) {
                $('#second').addClass('stable_div');
            } else {
                $('#second').removeClass('stable_div');
            }
            if (windowScroll > 10) {
                $('.extra_menu_list').addClass('fixed_bread');
            } else {
                $('.extra_menu_list').removeClass('fixed_bread');
            }
        },
        this.company_view_popupJs = function () {
            $('.popup_section img').click(function () {
                $('#company_view_popup').addClass('popup_active');
            });
            $('#company_view_popup button.btn_close').click(function () {
                $('#company_view_popup').removeClass('popup_active');
            });
        },

        this.tooltipJs = function () {
            $('.tooltipped').tooltip({
                delay: 50,
            });
        },

        this.emailTabJs = function () {
            $('.editor_btn button.btn').click(function () {
                var tab_id = $(this).attr('data-tab');
                // alert(tab_id);
                $('#accordion .mt-10').removeClass('current');

                $("#" + tab_id).addClass('current');
            });
        },
        this.sideMenuToggleJs = function () {
            $('.side_bar ul.collapsible_menu>li>a').click(function(){
                $(this).parent().toggleClass('active');
                $(this).siblings('.collapsible-body-content').slideToggle(500);
            });
        },


        this.init = function () {
            let _this = this;
            $(window).on('load', function () {
                _this.headerSidebar();
                // _this.hideBreadcrumb();
            });
            $(window).on('resize', function () {
                _this.headerSidebar();
                // _this.hideBreadcrumb();
            });
            $(window).scroll(function () {
                _this.headerSidebar();
                // _this.breadcrumbMenu();
            });
            $(document).ready(function ($) {
              //  setLoginDetails();
                _this.leftMobileMenuOpen();
                _this.leftMobileMenuClose();
                _this.select_box();
                _this.collapsibleJs();
                _this.chipDown();
                _this.chipPlaceholder();
                _this.chipAutoComplete();
                _this.sweetAlertJs();
                _this.addingClassFilter();
                _this.appSearchJs();
                _this.dropdownActionbtn();
                _this.breadcrumbList();
                _this.company_view_popupJs();
                _this.tooltipJs();
                _this.emailTabJs();
                _this.extra_menuJs();
                _this.notificationBellJs();
                _this.sideMenuToggleJs();
            });
        }
}
$(document).ready(function () {
    let initObj = new InitJs();
    initObj.init();
});
