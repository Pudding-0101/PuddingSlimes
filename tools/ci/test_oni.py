import unittest
from oni_log import validate
from oni_profile import EXP, OPTIONAL, WORKSHOP, configuration, preferences
import json

# Trimmed and anonymized from the original U60-766861-S Workshop failure.
BAD = """[ERROR] Exception while loading mod Pudding.Slimes
HarmonyLib.HarmonyException: Patching exception in method System.Void Edible::AddOnConsumeEffects(WorkerBase worker) ---> System.TypeInitializationException: The type initializer for 'FoodRehydratorConfig' threw an exception. ---> System.Collections.Generic.KeyNotFoundException: The given key 'Database.Personalities+PersonalityLoader' was not present in the dictionary.
[INFO] Failed to load mod slime ...disabling
"""
OK = '\n'.join('- %s loaded: %s' % (key,key==EXP) for key in (*OPTIONAL,EXP))+"""
[INFO] Loading mod content DLL [slime:3860300081] (provides LayerableFiles, DLL, Animation)
[INFO] Loading MOD dll: PuddingSlimes.dll
[INFO] [PuddingSlimes] 0.8.1 loaded
[INFO] [PuddingSlimes] Database patches ready
[INFO] [PuddingSlimes] Registered 11/11 station and research icons
[INFO] [PuddingSlimes] registered 19 adults
[INFO] [PuddingSlimes] registered 19 babies
[INFO] -- MAIN MENU --
"""

class Regression(unittest.TestCase):
    def verify(self,s,**kw):
        return validate(s,'0.8.1',WORKSHOP,{EXP},**kw)

    def test_bubble_roster(self):
        for version in ('0.8.2', '0.8.3', '0.8.4', '0.8.5', '0.8.6', '0.8.7'):
            old = OK.replace('0.8.1 loaded',version+' loaded')
            updated = old.replace('registered 19 ', 'registered 20 ')
            self.assertEqual(validate(updated,version,WORKSHOP,{EXP}),[])
            self.assertIn('initialization',validate(updated.replace(version+' loaded','0.8.1 loaded'),version,WORKSHOP,{EXP}))
            for kind in ('adults','babies'):
                missing = updated.replace('20 '+kind,'19 '+kind)
                self.assertIn('initialization',validate(missing,version,WORKSHOP,{EXP}))

    def test_clean(self):
        self.assertEqual(self.verify(OK),[])
        self.assertEqual(self.verify('[engine] Moono starting:\n'+OK,engine='moono'),[])

    def test_real_failure_even_if_menu_opens(self):
        self.assertTrue({'harmony','loader','db'}.issubset(self.verify(BAD+OK)))

    def test_graphics_even_if_menu_opens(self):
        for count in ['10/11', '0/0', '']:
            self.assertIn('slime-icons', self.verify(OK.replace('11/11', count)))
        self.assertFalse(self.verify(OK.replace('11/11', '12/12')))
        for warning in ['[PuddingSlimes] Cannot load PuddingNightglowSpice: missing',
                        '[PuddingSlimes] Cannot restore pudding_dish_kanim: missing',
                        '[PuddingSlimes] Using atlas for test: missing',
                        'pudding_dish_kanim tex count: [0]', 'tex count: [0] pudding_dish_kanim']:
            self.assertIn('slime-art', self.verify(OK+warning))
        self.assertFalse(self.verify(OK+'other_kanim tex count: [0]'))
        self.assertFalse(self.verify(OK+'[PuddingSlimes] Restored 1 animation atlases before build parsing'))

    def test_failed_boot(self):
        for bad in ['Crash!!!','NullReferenceException: boom','[ERROR] fault','Steam not initialized in time',
                    'Failed to load mod slime', 'Unhandled exception.']:
            with self.subTest(bad=bad):
                self.assertTrue(self.verify(OK+bad))
        for missing in ['-- MAIN MENU --','Database patches ready','0.8.1 loaded','19 adults',
                        '19 babies','PuddingSlimes.dll','3860300081','EXPANSION1_ID']:
            self.assertTrue(self.verify(OK.replace(missing,'')),missing)
        self.assertTrue(self.verify(OK+OK))
        self.assertTrue(self.verify(OK,engine='moono'))
        self.assertTrue(self.verify(OK.replace('False','True',1)))
        self.assertTrue(self.verify(OK.replace('3860300081','PuddingSlimes')))
        self.assertTrue(self.verify(OK+'Loading mod content DLL [x:123] (provides DLL)'))

    def test_world(self):
        for mode in ['load','new']:
            trace=OK+'Loading mod content DLL [driver:SlimeSmokeDriver] (provides DLL)\n'
            trace+=('Loading save file: x/SlimeCI-copy.sav' if mode=='load' else '[SlimeCI] LaunchClicked')
            trace+='\n-- GAME --\n[SlimeCI] PASS '+mode+' cells=123 worlds=2'
            def check(s):return self.verify(s,mode=mode,extras=['SlimeSmokeDriver'])
            self.assertFalse(check(trace))
            for bad in ['-- GAME --','PASS','SlimeCI-copy.sav' if mode=='load' else 'LaunchClicked']:
                self.assertTrue(check(trace.replace(bad,'')))
            self.assertTrue(check(trace.replace('cells=123','cells=0')))

    def test_profile(self):
        raw=b'strings:\n  a: test\nints:\n  DLC3_ID.ENABLED: 1\n  FullScreen: 1\n'
        update=preferences(raw,{EXP})
        self.assertEqual(update,preferences(update,{EXP}))
        self.assertIn(b'  DLC3_ID.ENABLED: 0',update)
        self.assertIn(b'  EXPANSION1_ID.ENABLED: 1',update)
        data=json.dumps({'mods':[{'label':{'id':id,'distribution_platform':k},
                         'enabledForDlc':[EXP]} for k,id in enumerate(['local',WORKSHOP])]}).encode()
        self.assertEqual([m['enabledForDlc'] for m in json.loads(configuration(data,WORKSHOP))['mods']],[[],[EXP]])
        with self.assertRaises(ValueError): configuration(data,'unknown')

if __name__=='__main__':
    unittest.main()
